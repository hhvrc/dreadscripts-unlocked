using System.Text.RegularExpressions;
using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace IlRename;

/// <summary>
/// Gives lambdas and local functions their compiler-generated names back, so ILSpy folds them into
/// the method they were written in.
///
/// The compiler moves a lambda or local function into a method of its own: on the closure class or
/// struct (<c>&lt;&gt;c__DisplayClass6_0</c>), on <c>&lt;&gt;c</c>, or on the enclosing type itself,
/// marked [CompilerGenerated]. It names them <c>&lt;Outer&gt;b__0</c> and <c>&lt;Outer&gt;g__Name|0</c>,
/// and ILSpy recognises a local function by that name alone. The obfuscator replaces it with an
/// ordinary one, which leaves the closure standing.
///
/// Every such method belongs to exactly one written method, its owner, found by following references
/// back through other generated methods and state machines. Everything belonging to one owner is
/// renamed together or not at all, because ILSpy keeps a closure when any method on it is unnamed.
///
/// What is restored is the name's shape, not the lost original: the owner's current name, the
/// method's current name for a local function, and a fresh ordinal. A method that is only ever turned
/// into a delegate becomes a lambda; the two are indistinguishable once compiled.
///
/// Runs after the map has been applied, so it sees final names.
/// </summary>
public sealed class GeneratedNameRestorer
{
    const string CompilerGenerated = "System.Runtime.CompilerServices.CompilerGeneratedAttribute";
    static readonly Regex ClosureName = new(@"^<>c(__DisplayClass\d+_\d+)?(`\d+)?$", RegexOptions.Compiled);
    static readonly Regex LocalFunction = new(@"^<.*>g__[^|]*\|\d+(_\d+)?$", RegexOptions.Compiled);
    static readonly Regex Identifier = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    sealed class Use
    {
        public readonly HashSet<MethodDef> From = new();
        public bool Called;
        public string Unsupported;
    }

    readonly ModuleDefMD _module;
    readonly Dictionary<MethodDef, Use> _generated = new();
    readonly Dictionary<TypeDef, MethodDef> _machines = new();
    readonly Dictionary<MethodDef, List<MemberRef>> _references = new();

    public GeneratedNameRestorer(ModuleDefMD module) => _module = module;

    /// <summary>Renames what is safe and logs every rename and refusal. Returns the local function count.</summary>
    public int Restore(TextWriter log)
    {
        foreach (var type in _module.GetTypes())
            foreach (var method in type.Methods)
            {
                if (IsGenerated(method))
                    _generated[method] = new Use();
                foreach (var attribute in method.CustomAttributes)
                    if (attribute.TypeFullName.EndsWith("StateMachineAttribute", StringComparison.Ordinal)
                        && attribute.ConstructorArguments.Count == 1
                        && (attribute.ConstructorArguments[0].Value as TypeSig)?.ToTypeDefOrRef().ResolveTypeDef() is { } machine)
                        _machines[machine] = method;
            }
        foreach (var type in _module.GetTypes())
            foreach (var method in type.Methods)
                if (method.HasBody)
                    foreach (var instruction in method.Body.Instructions)
                        Scan(method, instruction);

        var groups = new Dictionary<MethodDef, List<MethodDef>>();
        foreach (var method in _generated.Keys)
        {
            var owners = new HashSet<MethodDef>();
            FindOwners(method, owners, new HashSet<MethodDef>());
            if (owners.Count == 0)
                continue;       // nothing reaches it
            if (owners.Count > 1)
            {
                // Shared by several written methods, so it is not a lambda or local function.
                if (IsClosure(method.DeclaringType))
                    log.WriteLine($"  left {method.FullName}: used by {string.Join(", ", owners.Select(o => o.Name))}");
                continue;
            }
            var owner = owners.Single();
            if (!groups.TryGetValue(owner, out var members))
                groups[owner] = members = new List<MethodDef>();
            members.Add(method);
        }

        int restored = 0;
        foreach (var (owner, members) in groups.OrderBy(g => g.Key.MDToken.Raw))
        {
            if (Refusal(owner, members) is { } reason)
            {
                log.WriteLine($"  generated names left in {owner.DeclaringType.FullName}::{owner.Name}: {reason}");
                continue;
            }
            int ordinal = 0;
            foreach (var method in members.OrderBy(m => m.MDToken.Raw))
            {
                bool local = IsLocalFunction(owner, method);
                if (method.Name.String.StartsWith('<'))
                    continue;
                var name = local ? $"<{owner.Name}>g__{method.Name}|{owner.Rid}_{ordinal++}"
                                 : $"<{owner.Name}>b__{owner.Rid}_{ordinal++}";
                log.WriteLine($"  {(local ? "local function" : "lambda")} {method.DeclaringType.FullName}::{method.Name}  ->  {name}");
                method.Name = name;
                // A generic closure is reached by member references, which carry their own name.
                foreach (var reference in _references.GetValueOrDefault(method, []))
                    reference.Name = name;
                if (local)
                    restored++;
            }
        }
        return restored;
    }

    // A lambda has no type parameters of its own, only its owner's when it sits beside the owner.
    bool IsLocalFunction(MethodDef owner, MethodDef method) => _generated[method].Called
        || method.GenericParameters.Count > (IsClosure(method.DeclaringType) ? 0 : owner.GenericParameters.Count);

    static bool IsClosure(TypeDef type) => type?.DeclaringType is not null && ClosureName.IsMatch(type.Name.String);

    static bool IsGenerated(MethodDef method)
    {
        if (!method.HasBody || method.IsConstructor || method.IsVirtual)
            return false;
        // The compiler never puts a static method on a closure; the obfuscator's call wrappers are.
        if (IsClosure(method.DeclaringType))
            return !method.IsStatic;
        if (!method.CustomAttributes.Any(a => a.TypeFullName == CompilerGenerated) || method.IsPublic
            || method.SemanticsAttributes != MethodSemanticsAttributes.None)
            return false;
        // An accessor whose property or event was stripped is generated too. Only those touch the
        // generated backing field.
        return !method.Body.Instructions.Any(i => Definition(i.Operand) is FieldDef def
            && !IsClosure(def.DeclaringType)
            && def.CustomAttributes.Any(a => a.TypeFullName == CompilerGenerated));
    }

    /// <summary>
    /// The definition an operand names, when it is in this module. A generic type's own members are
    /// reached through member references, which dnlib resolves only with a resolver this tool never sets up.
    /// </summary>
    static object Definition(object operand) => operand switch
    {
        IMemberDef => operand,
        MethodSpec spec => Definition(spec.Method),
        MemberRef reference when (reference.Class as ITypeDefOrRef)?.ScopeType is TypeDef type
            => type.Resolve(reference, SigComparerOptions.PrivateScopeMethodIsComparable),
        _ => null,
    };

    void Scan(MethodDef from, Instruction instruction)
    {
        var reference = instruction.Operand as MemberRef ?? (instruction.Operand as MethodSpec)?.Method as MemberRef;
        var target = Definition(reference ?? instruction.Operand) as MethodDef;
        if (target is null || !_generated.TryGetValue(target, out var use))
            return;
        if (reference is not null)
        {
            if (!_references.TryGetValue(target, out var known))
                _references[target] = known = new List<MemberRef>();
            known.Add(reference);
        }
        use.From.Add(from);
        switch (instruction.OpCode.Code)
        {
            case Code.Call or Code.Callvirt:
                use.Called = true;
                break;
            case Code.Ldftn:
                break;
            default:
                use.Unsupported = $"{instruction.OpCode} of {target.Name}";
                break;
        }
    }

    /// <summary>The written methods that reach <paramref name="method"/> through generated ones.</summary>
    void FindOwners(MethodDef method, HashSet<MethodDef> owners, HashSet<MethodDef> seen)
    {
        if (!seen.Add(method))
            return;
        foreach (var user in _generated[method].From)
        {
            var from = user;
            while (_machines.TryGetValue(from.DeclaringType, out var kickoff))
                from = kickoff;
            if (_generated.ContainsKey(from))
                FindOwners(from, owners, seen);
            else
                owners.Add(from);
        }
    }

    string Refusal(MethodDef owner, List<MethodDef> members)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var method in members)
        {
            var host = IsClosure(method.DeclaringType) ? method.DeclaringType.DeclaringType : method.DeclaringType;
            if (host != owner.DeclaringType)
                return $"{method.Name} belongs to {host.FullName}";
            if (_generated[method].Unsupported is { } unsupported)
                return unsupported;
            if (!IsLocalFunction(owner, method) || LocalFunction.IsMatch(method.Name.String))
                continue;
            if (!Identifier.IsMatch(method.Name.String))
                return $"'{method.Name}' is not a plain identifier";
            if (!names.Add(method.Name.String))
                return $"two local functions are both named '{method.Name}'";
        }
        // Inside the owner a local function's name hides every other meaning of it. Captured
        // variables come back as the owner's locals.
        var taken = members.Where(m => IsClosure(m.DeclaringType)).SelectMany(m => m.DeclaringType.Fields)
            .Select(f => f.Name.String).Concat(owner.Parameters.Select(p => p.Name))
            .Concat(MemberNames(owner.DeclaringType, members)).ToHashSet(StringComparer.Ordinal);
        return names.FirstOrDefault(taken.Contains) is { } clash
            ? $"'{clash}' is also a member, parameter or captured variable in scope" : null;
    }

    /// <summary>Names reachable unqualified in <paramref name="type"/>, apart from <paramref name="moving"/>.</summary>
    static IEnumerable<string> MemberNames(TypeDef type, List<MethodDef> moving)
    {
        for (var outer = type; outer is not null; outer = outer.DeclaringType)
        {
            // Bases outside this module are not walked: the tool never loads the reference set.
            var seen = new HashSet<TypeDef>();
            for (var t = outer; t is not null && seen.Add(t); t = t.BaseType as TypeDef)
            {
                foreach (var m in t.Methods.Except(moving)) yield return m.Name;
                foreach (var f in t.Fields) yield return f.Name;
                foreach (var p in t.Properties) yield return p.Name;
                foreach (var e in t.Events) yield return e.Name;
                foreach (var n in t.NestedTypes) yield return n.Name;
            }
        }
    }
}
