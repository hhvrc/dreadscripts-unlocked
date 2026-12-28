using System.Text.RegularExpressions;
using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace IlRename;

/// <summary>
/// Gives closure methods that are called directly their compiler-generated local-function names
/// back, so ILSpy folds them into the method that owns them.
///
/// A C# local function that shares captured state with a lambda is compiled to an instance method
/// of the closure class (<c>&lt;&gt;c__DisplayClass6_0</c>) named <c>&lt;Outer&gt;g__Name|0</c>. The
/// obfuscator replaces that name with an ordinary one. The closure class keeps its own name, and
/// ILSpy still inlines its lambdas, but it recognises a local function by the method name alone: a
/// directly called closure method without it keeps the whole closure class standing, with the owning
/// method reading <c>closure.ComputePage()</c> through an explicit closure instance.
///
/// What is restored is the name's *shape*, not the lost original: the outer method's current name,
/// the method's current name (whatever the map or de4dot left) and a fresh ordinal. ILSpy 9.1 needs
/// every directly called method of a closure tagged at once -- tagging one of two leaves the class
/// standing -- so a closure is restored whole or not at all.
///
/// A method that is only ever turned into a delegate is a lambda (or a local function used as one;
/// the two are indistinguishable here) and is left alone: ILSpy already inlines it.
///
/// Runs after the map has been applied, so it sees final names. It renames MethodDefs only; every
/// call site follows by token. A generic call is eligible only when its MethodSpec points
/// directly at the definition. Noncapturing lambdas nested in a restored function get
/// generated names only when their uses all construct delegates in that function.
///
/// One nested shape is restored too: a local function that opens a scope of its own gets a child
/// closure holding the parent closure in a field, with the function's lambdas on the child. ILSpy
/// folds that only when the parent's local functions *and* the children's lambdas carry generated
/// names (the parent field's name is irrelevant), so both are renamed together or not at all.
/// An async local can also keep its receiver in its own generated state machine.
/// Any other closure held in a field is refused.
/// </summary>
public sealed class LocalFunctionRestorer
{
    // The arity suffix is matched only so a generic closure is tracked and its refusal reported.
    static readonly Regex DisplayClassName = new(@"^<>c__DisplayClass\d+_\d+(`\d+)?$", RegexOptions.Compiled);
    // Already carrying the generated name: an assembly that was never obfuscated, or a second run.
    static readonly Regex Restored = new(@"^<.*>g__[^|]*\|\d+(_\d+)?$", RegexOptions.Compiled);
    static readonly Regex Identifier = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    sealed class Usage
    {
        public readonly Dictionary<MethodDef, int> Creations = new();
        public readonly HashSet<MethodDef> OutsideReferrers = new();
        public readonly Dictionary<MethodDef, int> Calls = new();
        // Fields of other closure classes typed exactly as this closure, and the outside
        // methods that touch this closure's methods rather than only its fields.
        public readonly List<FieldDef> Holders = new();
        public readonly HashSet<(MethodDef Caller, MethodDef Target)> MethodUsers = new();
        public string Unsupported;
    }

    // Noncapturing callbacks inside a reconstructed local function still appear
    // as method groups on <>c unless their generated lambda name is recognizable.
    readonly Dictionary<MethodDef, MethodDef> _callbacks = new();
    readonly HashSet<MethodDef> _blocked = new();
    readonly HashSet<string> _indirectNames = new(StringComparer.Ordinal);
    readonly ModuleDefMD _module;
    readonly HashSet<string> _literals = new(StringComparer.Ordinal);
    readonly Dictionary<TypeDef, Usage> _closures = new();

    public LocalFunctionRestorer(ModuleDefMD module) => _module = module;

    /// <summary>Renames what is safe, logs each rename and each closure left alone. Returns the count.</summary>
    public int Restore(TextWriter log)
    {
        foreach (var type in _module.GetTypes())
            if (type.DeclaringType is not null && DisplayClassName.IsMatch(type.Name.String))
                _closures[type] = new Usage();
        if (_closures.Count == 0)
            return 0;
        Scan();

        int restored = 0;
        foreach (var (closure, usage) in _closures.OrderBy(c => c.Key.MDToken.Raw))
        {
            // A delegate-only parent can still leave its nested callbacks visible.
            var called = closure.Methods.Where(m => usage.Calls.ContainsKey(m)).ToList();
            if (called.Count == 0 ? usage.Holders.Count != 1 : called.All(m => Restored.IsMatch(m.Name.String)))
                continue;
            var reason = Refusal(closure, usage, called, out var creator, out var lambdas);
            if (reason is not null)
            {
                if (called.Count != 0)
                    log.WriteLine($"  local functions left in {closure.FullName}: {reason}");
                continue;
            }
            for (int i = 0; i < called.Count; i++)
            {
                var newName = $"<{creator.Name}>g__{called[i].Name}|{i}";
                log.WriteLine($"  local function {closure.FullName}::{called[i].Name}  ->  {newName}");
                called[i].Name = newName;
                restored++;
            }
            for (int i = 0; i < lambdas.Count; i++)
            {
                var newName = $"<{creator.Name}>b__{called.Count + i}";
                log.WriteLine($"  nested lambda {lambdas[i].FullName} -> {newName}");
                lambdas[i].Name = newName;
            }
        }
        foreach (var (callback, caller) in _callbacks)
        {
            if (_blocked.Contains(callback) || !Restored.IsMatch(caller.Name.String)
                || _literals.Contains(callback.Name.String) || _indirectNames.Contains(callback.Name.String))
                continue;
            string outer = caller.Name.String.Split('>')[0];
            var name = $"{outer}>b__{callback.Rid}_0";
            if (callback.DeclaringType.Methods.Any(m => m.Name == name))
                continue;
            log.WriteLine($"  nested lambda {callback.FullName} -> {name}");
            callback.Name = name;
        }
        return restored;
    }

    // ------------------------------------------------------------------ guards

    string Refusal(TypeDef closure, Usage usage, List<MethodDef> called, out MethodDef creator,
                   out List<MethodDef> lambdas)
    {
        creator = null;
        lambdas = new List<MethodDef>();
        var machines = new HashSet<TypeDef>();
        foreach (var nested in closure.NestedTypes)
        {
            if (!IsAsyncReceiver(closure, nested, called))
                return "unrecognized nested type";
            machines.Add(nested);
        }
        if (ShapeProblem(closure, allowNested: machines.Count != 0) is { } shape)
            return shape;
        if (usage.Unsupported is not null)
            return usage.Unsupported;
        var children = new HashSet<TypeDef>();
        foreach (var field in usage.Holders)
        {
            if (ChildProblem(closure, usage, called, field, lambdas) is { } why)
                return $"held in field {field.DeclaringType.FullName}::{field.Name} ({why})";
            children.Add(field.DeclaringType);
        }

        if (usage.Creations.Count != 1 || usage.Creations.Values.Single() != 1)
            return $"constructed at {usage.Creations.Values.Sum()} site(s) in "
                   + $"{usage.Creations.Count} method(s); exactly one is required";
        var owner = creator = usage.Creations.Keys.Single();
        if (usage.OutsideReferrers.FirstOrDefault(m => m != owner && !children.Contains(m.DeclaringType)
                && !(machines.Contains(m.DeclaringType) && m.Name == "MoveNext"))
            is { } stranger)
            return $"also referenced from {stranger.DeclaringType.FullName}::{stranger.Name}";
        if (owner.DeclaringType != closure.DeclaringType)
            return $"constructed in {owner.DeclaringType.FullName}, not in its declaring type";
        if (owner.HasGenericParameters)
            return $"its owner {owner.Name} is generic";

        foreach (var m in called)
        {
            if (m.IsStatic || m.IsVirtual || m.IsConstructor || !m.IsAssembly || !m.HasBody)
                return $"directly called {m.Name} is not a plain internal instance method";
            if (!Identifier.IsMatch(m.Name.String))
                return $"directly called '{m.Name}' is not a plain identifier";
        }

        var names = called.Select(m => m.Name.String).ToList();
        if (names.GroupBy(n => n).FirstOrDefault(g => g.Count() > 1) is { } twice)
            return $"two directly called methods are both named '{twice.Key}'";
        // Inside the owner a local function's name shadows everything below. The closure's fields
        // come back as the owner's locals, and the owner's own type supplies whatever it reaches
        // unqualified, so a clash with either yields source that compiles to something else.
        var taken = closure.Fields.Select(f => f.Name.String)
            .Concat(owner.Parameters.Select(p => p.Name))
            .Concat(EnclosingMemberNames(closure.DeclaringType))
            .ToHashSet(StringComparer.Ordinal);
        if (names.FirstOrDefault(taken.Contains) is { } clash)
            return $"'{clash}' is also a member, parameter or captured variable in scope";
        if (names.FirstOrDefault(_literals.Contains) is { } literal)
            return $"'{literal}' also appears as a string literal (possible reflection lookup)";
        var existing = closure.Methods.Select(m => m.Name.String).ToHashSet(StringComparer.Ordinal);
        for (int i = 0; i < called.Count; i++)
            if (existing.Contains($"<{owner.Name}>g__{names[i]}|{i}"))
                return "a method with the restored name already exists";
        return null;
    }

    /// <summary>
    /// Whether <paramref name="field"/> belongs to a child closure of the one supported shape:
    /// created once, inside a local function or callback of the parent, which stores its own
    /// <c>this</c> into the field; nothing but delegate-only lambdas on it, which read the parent's
    /// captured variables through the field and can call its restored local functions.
    /// Returns null and collects the child's lambdas when it is.
    /// </summary>
    string ChildProblem(TypeDef parent, Usage usage, List<MethodDef> called, FieldDef field,
                        List<MethodDef> lambdas)
    {
        var child = field.DeclaringType;
        var own = _closures[child];
        if (child.DeclaringType != parent.DeclaringType || ShapeProblem(child) is not null)
            return "the holder is not a plain sibling closure";
        if (own.Unsupported is not null)
            return $"the holder is {own.Unsupported}";
        if (own.Holders.Count != 0)
            return "the holder is itself held by a deeper closure";
        if (field.IsStatic || child.Fields.Count(f => ClosuresIn(f.FieldType).Any()) != 1)
            return "the holder does not have exactly one closure field";
        if (own.Calls.Count != 0)
            return "the holder has directly called methods";
        if (own.Creations.Count != 1 || own.Creations.Values.Single() != 1
            || own.Creations.Keys.Single() is not { } scope
            || scope.DeclaringType != parent || !scope.HasBody)
            return "the holder is not created once in a method of this closure";
        if (!called.Contains(scope) && (called.Count != 0 || scope.IsStatic || !scope.IsAssembly
            || scope.IsVirtual || scope.HasGenericParameters || scope.IsConstructor
            || !usage.MethodUsers.Any(edge => edge.Target == scope)))
            return "the creating method is not a local function or callback";
        if (own.OutsideReferrers.Any(m => m != scope))
            return "the holder is used outside the method that creates it";
        if (usage.MethodUsers.Any(edge => edge.Caller.DeclaringType == child && !called.Contains(edge.Target)))
            return "the holder references a parent method that cannot be restored";

        var code = scope.Body.Instructions;
        int stores = 0;
        for (int i = 0; i < code.Count; i++)
        {
            if (code[i].Operand != field)
                continue;
            if (code[i].OpCode.Code != Code.Stfld || i == 0 || code[i - 1].OpCode.Code != Code.Ldarg_0)
                return "the field is not simply assigned the creating closure";
            stores++;
        }
        if (stores != 1)
            return "the field is not assigned exactly once";

        var found = new List<MethodDef>();
        foreach (var m in child.Methods)
        {
            if (m.HasBody && m.Body.Instructions.Any(x => x.Operand == field && x.OpCode.Code != Code.Ldfld))
                return "the field is written or addressed by its own closure";
            if (m.IsConstructor)
                continue;
            if (m.IsStatic || m.IsVirtual || !m.IsAssembly || !m.HasBody || m.HasGenericParameters
                || !Identifier.IsMatch(m.Name.String))
                return $"the holder's {m.Name} is not a plain lambda method";
            if (_literals.Contains(m.Name.String))
                return $"'{m.Name}' also appears as a string literal";
            if (!own.MethodUsers.Contains((scope, m)))
                return "the holder has a method not used by the creating scope";
            found.Add(m);
        }
        if (found.Count == 0)
            return "the holder has no lambdas";
        lambdas.AddRange(found);
        return null;
    }

    // Only the compiler's async kickoff method may save this receiver. A nested
    // type alone says nothing about whether the captured state escapes.
    static bool IsAsyncReceiver(TypeDef closure, TypeDef machine, List<MethodDef> called)
    {
        if (!machine.IsValueType || machine.HasGenericParameters || machine.HasNestedTypes
            || !machine.Interfaces.Any(i => i.Interface.FullName == "System.Runtime.CompilerServices.IAsyncStateMachine"))
            return false;
        var receivers = machine.Fields.Where(f => f.FieldType.ToTypeDefOrRef() == closure).ToList();
        if (receivers.Count != 1 || receivers[0].IsStatic)
            return false;
        var kickoff = called.Where(m => m.CustomAttributes.Any(a =>
            a.TypeFullName == "System.Runtime.CompilerServices.AsyncStateMachineAttribute"
            && a.ConstructorArguments.Count == 1 && a.ConstructorArguments[0].Value is TypeSig sig
            && sig.ToTypeDefOrRef() == machine)).ToList();
        if (kickoff.Count != 1 || !kickoff[0].HasBody)
            return false;
        var code = kickoff[0].Body.Instructions;
        int stores = 0;
        for (int i = 0; i < code.Count; i++)
            if (code[i].Operand == receivers[0])
            {
                if (i == 0 || code[i].OpCode.Code != Code.Stfld || code[i - 1].OpCode.Code != Code.Ldarg_0)
                    return false;
                stores++;
            }
        return stores == 1;
    }

    static string ShapeProblem(TypeDef t, bool allowNested = false)
    {
        if (t.HasGenericParameters)
            return "generic closure class";
        if (!t.IsClass || t.IsValueType || t.IsInterface || !t.IsSealed || t.IsAbstract)
            return "not a sealed class";
        if (t.BaseType?.FullName != "System.Object" || t.HasInterfaces)
            return "has a base type or interfaces";
        if ((!allowNested && t.HasNestedTypes) || t.HasProperties || t.HasEvents)
            return "has nested types, properties or events";
        if (!t.CustomAttributes.Any(a => a.TypeFullName
                == "System.Runtime.CompilerServices.CompilerGeneratedAttribute"))
            return "not marked [CompilerGenerated]";
        var ctors = t.Methods.Where(m => m.IsConstructor).ToList();
        if (ctors.Count != 1 || ctors[0].IsStatic || ctors[0].MethodSig.Params.Count != 0)
            return "does not have exactly one parameterless instance constructor";
        return null;
    }

    /// <summary>Member names reachable unqualified from code in <paramref name="type"/>.</summary>
    static IEnumerable<string> EnclosingMemberNames(TypeDef type)
    {
        for (var outer = type; outer is not null; outer = outer.DeclaringType)
        {
            // Bases outside this module are not walked: their members are not in reach of a rename
            // here, and resolving them would need the reference set this tool never loads.
            var seen = new HashSet<TypeDef>();
            for (var t = outer; t is not null && seen.Add(t); t = t.BaseType as TypeDef)
            {
                foreach (var m in t.Methods) yield return m.Name;
                foreach (var f in t.Fields) yield return f.Name;
                foreach (var p in t.Properties) yield return p.Name;
                foreach (var e in t.Events) yield return e.Name;
                foreach (var n in t.NestedTypes) yield return n.Name;
            }
        }
    }

    // ------------------------------------------------------------------ usage scan

    void Scan()
    {
        foreach (var type in _module.GetTypes())
        {
            foreach (var field in type.Fields)
                foreach (var closure in ClosuresIn(field.FieldType))
                {
                    if (closure == type)
                        continue;
                    // Refusal validates every nested state machine against the
                    // directly called methods once the instruction scan is complete.
                    if (type.DeclaringType == closure && field.FieldType is TypeDefOrRefSig receiver
                        && receiver.TypeDefOrRef == closure)
                        continue;
                    // Judged with everything else known about both closures, in Refusal.
                    if (_closures.ContainsKey(type) && field.FieldType is TypeDefOrRefSig direct
                        && direct.TypeDefOrRef == closure)
                        _closures[closure].Holders.Add(field);
                    else
                        Unsupported(closure, $"held in field {type.FullName}::{field.Name}");
                }

            foreach (var method in type.Methods)
            {
                foreach (var sig in method.MethodSig.Params.Append(method.MethodSig.RetType))
                    foreach (var closure in ClosuresIn(sig))
                        Unsupported(closure, $"in the signature of {type.FullName}::{method.Name}");
                if (!method.HasBody)
                    continue;
                foreach (var local in method.Body.Variables)
                    foreach (var closure in ClosuresIn(local.Type))
                        Referenced(closure, method);
                var code = method.Body.Instructions;
                for (int i = 0; i < code.Count; i++)
                {
                    ScanOperand(method, code[i]);
                    if (code[i].Operand is MethodDef target && target.DeclaringType?.Name == "<>c")
                        ObserveCallback(method, target, code, i);
                }
            }
        }
    }

    void ObserveCallback(MethodDef from, MethodDef target, IList<Instruction> code, int i)
    {
        var cache = target.DeclaringType;
        if (target.IsConstructor || !Identifier.IsMatch(target.Name.String))
            return;
        if (target.IsStatic || target.IsVirtual || !target.IsAssembly || !target.HasBody
            || target.HasGenericParameters || cache.HasGenericParameters || !cache.IsSealed
            || !cache.CustomAttributes.Any(a => a.TypeFullName == "System.Runtime.CompilerServices.CompilerGeneratedAttribute")
            || !_closures.ContainsKey(from.DeclaringType) || from.DeclaringType.DeclaringType != cache.DeclaringType
            || code[i].OpCode.Code != Code.Ldftn || i == 0 || i + 1 >= code.Count
            || code[i - 1].OpCode.Code != Code.Ldsfld
            || code[i - 1].Operand is not FieldDef { IsStatic: true, IsInitOnly: true } field
            || field.DeclaringType != cache || field.FieldType.ToTypeDefOrRef() != cache
            || code[i + 1].OpCode.Code != Code.Newobj
            || code[i + 1].Operand is not IMethod ctor
            || ctor.MethodSig?.Params.Count != 2
            || ctor.MethodSig.Params[0].ElementType != ElementType.Object
            || ctor.MethodSig.Params[1].ElementType != ElementType.I
            || (_callbacks.TryGetValue(target, out var previous) && previous != from))
        {
            _blocked.Add(target);
            return;
        }
        _callbacks[target] = from;
    }

    void ScanOperand(MethodDef from, Instruction insn)
    {
        if (insn.OpCode.Code == Code.Ldstr && insn.Operand is string literal)
            _literals.Add(literal);
        switch (insn.Operand)
        {
            case MethodDef target when _closures.TryGetValue(target.DeclaringType, out var usage):
                Referenced(target.DeclaringType, from);
                if (from.DeclaringType != target.DeclaringType)
                    usage.MethodUsers.Add((from, target));
                switch (insn.OpCode.Code)
                {
                    case Code.Newobj:
                        usage.Creations[from] = usage.Creations.GetValueOrDefault(from) + 1;
                        break;
                    case Code.Call or Code.Callvirt when !target.IsConstructor:
                        if (target.HasGenericParameters)
                            Unsupported(target.DeclaringType, "open generic call");
                        usage.Calls[target] = usage.Calls.GetValueOrDefault(target) + 1;
                        break;
                    case Code.Ldftn:
                        break;              // delegate creation: a lambda, nothing to do
                    default:
                        Unsupported(target.DeclaringType,
                                    $"{insn.OpCode} of {target.Name} in {from.DeclaringType.FullName}::{from.Name}");
                        break;
                }
                break;
            case FieldDef field when _closures.ContainsKey(field.DeclaringType):
                Referenced(field.DeclaringType, from);
                break;
            // A non-generic type in this module is reached by definition token. Any other route to a
            // closure (a MemberRef, a generic instantiation, a bare type token for a cast or
            // typeof) is not something the compiler emits for the shape handled here.
            case MemberRef member:
                // A name-based reference would no longer bind after a MethodDef rename.
                if (member.IsMethodRef && member.DeclaringType?.Name == "<>c")
                    _indirectNames.Add(member.Name.String);
                foreach (var closure in ClosuresIn(member.DeclaringType?.ToTypeSig()))
                {
                    Unsupported(closure, $"reached through a member reference in {from.DeclaringType.FullName}::{from.Name}");
                    // Counted only so the refusal is reported instead of passing for a closure
                    // that holds nothing but lambdas.
                    if (member.IsMethodRef && insn.OpCode.Code is Code.Call or Code.Callvirt
                        && closure.Methods.FirstOrDefault(m => m.Name == member.Name) is { } named)
                        _closures[closure].Calls[named] = _closures[closure].Calls.GetValueOrDefault(named) + 1;
                }
                break;
            // A closed generic local function still uses the same MethodDef token.
            // Keep member references, delegate conversions and malformed calls out.
            case MethodSpec { Method: MethodDef generic } spec
                when _closures.TryGetValue(generic.DeclaringType, out var ownerUsage):
                Referenced(generic.DeclaringType, from);
                if (from.DeclaringType != generic.DeclaringType)
                    ownerUsage.MethodUsers.Add((from, generic));
                if (insn.OpCode.Code is Code.Call or Code.Callvirt && generic.HasGenericParameters
                    && spec.GenericInstMethodSig?.GenericArguments.Count == generic.GenericParameters.Count)
                    ownerUsage.Calls[generic] = ownerUsage.Calls.GetValueOrDefault(generic) + 1;
                else
                    Unsupported(generic.DeclaringType, $"unsupported generic reference to {generic.Name}");
                break;
            case MethodSpec spec:
                if (spec.Method?.DeclaringType?.Name == "<>c")
                    _indirectNames.Add(spec.Method.Name.String);
                foreach (var closure in ClosuresIn(spec.Method?.DeclaringType?.ToTypeSig()))
                    Unsupported(closure, $"reached through a generic method in {from.DeclaringType.FullName}::{from.Name}");
                break;
            case ITypeDefOrRef typeOperand:
                foreach (var closure in ClosuresIn(typeOperand.ToTypeSig()))
                    Unsupported(closure, $"{insn.OpCode} on the closure type in {from.DeclaringType.FullName}::{from.Name}");
                break;
        }
    }

    void Referenced(TypeDef closure, MethodDef from)
    {
        if (from.DeclaringType != closure)
            _closures[closure].OutsideReferrers.Add(from);
    }

    void Unsupported(TypeDef closure, string why) => _closures[closure].Unsupported ??= why;

    /// <summary>Every tracked closure class mentioned anywhere inside a type signature.</summary>
    IEnumerable<TypeDef> ClosuresIn(TypeSig sig)
    {
        switch (sig)
        {
            case TypeDefOrRefSig leaf:
                // Only a name that looks like a closure is worth resolving; everything else is an
                // ordinary type, most of them in assemblies that are not loaded.
                var def = leaf.TypeDefOrRef as TypeDef
                          ?? (leaf.TypeDefOrRef is TypeRef r && DisplayClassName.IsMatch(r.Name.String)
                              ? r.Resolve() : null);
                if (def is not null && _closures.ContainsKey(def))
                    yield return def;
                break;
            case GenericInstSig generic:
                foreach (var c in ClosuresIn(generic.GenericType)) yield return c;
                foreach (var arg in generic.GenericArguments)
                    foreach (var c in ClosuresIn(arg)) yield return c;
                break;
            case ModifierSig modifier:
                foreach (var c in ClosuresIn(modifier.Modifier.ToTypeSig())) yield return c;
                foreach (var c in ClosuresIn(modifier.Next)) yield return c;
                break;
            case FnPtrSig pointer when pointer.MethodSig is { } fn:
                foreach (var p in fn.Params.Append(fn.RetType))
                    foreach (var c in ClosuresIn(p)) yield return c;
                break;
            case NonLeafSig wrapper:
                foreach (var c in ClosuresIn(wrapper.Next)) yield return c;
                break;
        }
    }
}
