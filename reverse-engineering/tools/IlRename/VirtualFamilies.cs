using dnlib.DotNet;

namespace IlRename;

/// <summary>
/// Groups each virtual method with its overrides, for the families that live entirely in this module.
/// Overriding is matched by name and signature, so such a family can be renamed, but only all at once.
/// </summary>
public sealed class VirtualFamilies
{
    static readonly SigComparer Signatures = new();

    readonly ModuleDef _module;
    readonly Dictionary<MethodDef, List<MethodDef>> _membersByRoot = new();

    public VirtualFamilies(ModuleDef module)
    {
        _module = module;
        foreach (var method in module.GetTypes().SelectMany(t => t.Methods).Where(m => m.IsVirtual))
        {
            var root = FindRoot(method);
            if (root is null)
                continue;
            if (!_membersByRoot.TryGetValue(root, out var members))
                _membersByRoot.Add(root, members = new List<MethodDef>());
            members.Add(method);
        }
    }

    /// <summary>Every method that must share this one's name, or null with the reason it is fixed.</summary>
    public IReadOnlyList<MethodDef> FamilyOf(MethodDef method, out string reason)
    {
        reason = null;
        var root = FindRoot(method);
        if (root is null)
        {
            reason = "overrides or implements a member outside this assembly's class hierarchy";
            return null;
        }
        var members = _membersByRoot[root];
        // An override of the family itself is bound by token and follows the rename.
        if (members.SelectMany(m => m.Overrides)
            .Any(o => o.MethodDeclaration is not MethodDef declaration || !members.Contains(declaration)))
            reason = "the family explicitly overrides another method";
        else if (Descendants(root.DeclaringType).Any(t => MayImplementInterface(t, root)))
            reason = "it may implement an interface method";
        return reason is null ? members : null;
    }

    /// <summary>The method that introduced this one's slot, or null when that is not in this module.</summary>
    static MethodDef FindRoot(MethodDef method)
    {
        if (method.DeclaringType.IsInterface)
            return null;
        var slot = method;
        for (var type = method.DeclaringType; !slot.IsNewSlot;)
        {
            // A generic base would need its arguments substituted before signatures can be compared.
            type = type.BaseType as TypeDef;
            if (type is null)
                return null;
            slot = type.Methods.FirstOrDefault(m => m.IsVirtual && SameSlot(m, method)) ?? slot;
        }
        return slot;
    }

    static bool SameSlot(MethodDef a, MethodDef b) =>
        a.Name == b.Name && Signatures.Equals(a.MethodSig, b.MethodSig);

    IEnumerable<TypeDef> Descendants(TypeDef root) => _module.GetTypes().Where(t => HasBase(t, root));

    static bool HasBase(TypeDef type, TypeDef root)
    {
        for (var t = type; t is not null; t = t.BaseType?.ScopeType as TypeDef)
        {
            if (t == root)
                return true;
        }
        return false;
    }

    static bool MayImplementInterface(TypeDef type, MethodDef method) =>
        type.Interfaces.Any(i => InterfaceHas(i.Interface, method.Name));

    static bool InterfaceHas(ITypeDefOrRef reference, UTF8String name)
    {
        // An interface that cannot be found might declare anything.
        var type = reference.ResolveTypeDef();
        return type is null || type.Methods.Any(m => m.Name == name)
               || type.Interfaces.Any(i => InterfaceHas(i.Interface, name));
    }

    /// <summary>
    /// A virtual method outside the family that would share its new name and signature, up or down the
    /// hierarchy. One would start overriding the other.
    /// </summary>
    public MethodDef FindCapture(IReadOnlyList<MethodDef> family, string newName,
                                 Func<MethodDef, string> finalName)
    {
        var own = family.ToHashSet();
        return _module.GetTypes()
            .Where(t => family.Any(m => HasBase(t, m.DeclaringType) || HasBase(m.DeclaringType, t)))
            .SelectMany(t => t.Methods)
            .FirstOrDefault(m => m.IsVirtual && !own.Contains(m) && finalName(m) == newName
                                 && Signatures.Equals(m.MethodSig, family[0].MethodSig));
    }
}
