// Shared by both tools: Local attribution, version and menu controls.
//   reverse-engineering/export/ADOverhaul2022/DreadScripts/ADOverhaul/ADOverhaul.cs
//   reverse-engineering/export/ControllerEditor/DreadScripts/ControllerEditor/ControllerEditor.cs
//
// Closest original methods, ADOverhaul2022 name and line / ControllerEditor name and line:
//   DrawLicenseHolderInfo 6509 / DrawLicenseHolderInfo 7453 -> Draw
//   DrawToolHeader 6918 / DrawToolFooter 7927 -> DrawToolbar
//   ShowContextMenu 6950 / ShowContextMenu 7977 -> BuildMenu
//   DrawCreditLink 6798 / DrawCreditLink 7803 -> DrawCreditLink
//
// Line numbers are relative to the decompiled snapshot at the time of the audit; the member
// names are the durable reference.
//
// DELIBERATE DEVIATION
// Draw keeps the original two-box row and its place above the tool header, but shows fixed
// cosmetic text. The original showed the license variant and the licensee name, and hid the
// second box when no name was set.
// DrawToolbar draws only the row. Callers own the surrounding box and the update banner.
// BuildMenu puts the caller's items first, then this project's issue and repository links. The
// original update check, feedback, verification, store and terms entries are absent. Controller
// Editor supplies its documentation, sample and changelog links through AddHelpLinks.
// DrawCreditLink names this restoration and drops the hover underline drawn by MarkAsLink and
// DrawLinkUnderline. Controller Editor's adjacent SupportWindow button is also absent.
// InstalledVersion reads the package manifest. The originals drew a compiled-in version string.
//
// NOTES
// ControllerEditor's compact toolbar, DrawCompactToolHeader at 7960, has no caller in the export.
//
// Audit status: VERIFIED -- the eight original methods and their settings and inspector callers were
// read against every method here. Row order, icon button, version label, flexible space and the
// transparent credit button match. This covers the ported part only, and most of the file has no
// original. By reading Unity 2022.3 source, FindForAssembly returns null outside a package and the
// manifest search then reaches package.json from either tool's script GUID. The menu and both
// version paths were not run in Unity for this audit.

using UnityEditor;
using UnityEngine;

namespace DreadScripts.Common
{
    internal sealed class LicenseFooter
    {
        private static readonly string[] Messages =
        {
            "bypassed",
            "unrestricted",
            "overridden",
            "removed",
            "undefined",
            "what license?",
            "no comment",
            "fixed by claude",
            "vibecoded",
            "nah bro",
            "sike you thought",
            "yeeted",
            "get yo stupid ass drm outta here",
            "de4dot go brrrr",
            "claude go brrr",
            "NullReferenceException",
            "NotImplementedException",
            "Deprecated",
            "Isekaid",
            "Nuh uh",
            "absolutely not",
            "uhhh where the fuck it go",
            "was here earlier",
            "not needed",
        };

        private static readonly System.Random Picker = new System.Random();
        private readonly string message;
        private GUIStyle left, right;

        internal LicenseFooter()
        {
            // Editors can be constructed on a loading thread. Leave Unity's RNG untouched.
            lock (Picker)
                message = "License: " + Messages[Picker.Next(Messages.Length)];
        }

        internal void Draw()
        {
            if (left == null)
            {
                left = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
                {
                    fontStyle = FontStyle.Italic, alignment = TextAnchor.UpperLeft,
                    wordWrap = true, fixedHeight = 0
                };
                right = new GUIStyle(left) { alignment = TextAnchor.UpperRight, wordWrap = false };
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new GUILayout.HorizontalScope(GUI.skin.box, GUILayout.ExpandWidth(true)))
                    GUILayout.Label(message, left, GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));
                using (new GUILayout.HorizontalScope(GUI.skin.box, GUILayout.ExpandWidth(false)))
                    GUILayout.Label("Authorized For: Everyone", right, GUILayout.ExpandWidth(false));
            }
        }

        [System.Serializable] private sealed class Manifest { public string version = ""; }
        internal static string InstalledVersion(System.Type tool, string scriptGuid)
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(tool.Assembly);
            if (package != null) return package.version;
            // The combined archive is extracted into Assets without registering a UPM package.
            var path = AssetDatabase.GUIDToAssetPath(scriptGuid);
            for (var dir = System.IO.Path.GetDirectoryName(path); !string.IsNullOrEmpty(dir);
                dir = System.IO.Path.GetDirectoryName(dir))
            {
                var manifest = System.IO.Path.Combine(dir, "package.json");
                if (System.IO.File.Exists(manifest))
                    return JsonUtility.FromJson<Manifest>(System.IO.File.ReadAllText(manifest)).version;
            }
            return "";
        }

        /// <summary>This restoration's repository, linked from the menu and the credit label.</summary>
        private const string RestorationRepositoryUrl = "https://github.com/hhvrc/dreadscripts-unlocked";

        internal static void DrawToolbar(ToolStyles styles, CachedIcon menuIcon, string version,
            System.Action<GenericMenu> menuItems, System.Action afterMenu = null, System.Action trailing = null)
        {
            using var row = new GUILayout.HorizontalScope();
            if (styles.IconButton(menuIcon)) BuildMenu(menuItems).ShowAsContext();
            afterMenu?.Invoke();
            if (!string.IsNullOrEmpty(version))
                GUILayout.Label("v" + version, styles.noteLeftTight, GUILayout.ExpandWidth(false));
            if (trailing != null) trailing();
            else
            {
                GUILayout.FlexibleSpace();
                DrawCreditLink(styles.linkNote);
            }
        }

        internal static GenericMenu BuildMenu(System.Action<GenericMenu> extraMenuItems = null)
        {
            var menu = new GenericMenu();
            extraMenuItems?.Invoke(menu);
            if (menu.GetItemCount() > 0) menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Report a Bug"), false,
                () => Application.OpenURL(RestorationRepositoryUrl + "/issues"));
            menu.AddItem(new GUIContent("GitHub Repository"), false,
                () => Application.OpenURL(RestorationRepositoryUrl));
            return menu;
        }

        /// <summary>Draws the restoration credit at the foot of the window, as a link.</summary>
        /// <remarks>
        /// The label is a <see cref="GUILayout.Button(GUIContent, GUIStyle, GUILayoutOption[])"/>
        /// with its background colour cleared, so it reads as text but behaves as a link. The URL is
        /// duplicated as the tooltip so hovering shows where it goes, matching the shipped build.
        ///
        /// </remarks>
        internal static void DrawCreditLink(GUIStyle style)
        {
            using (new GUIColorScope(GUIColorScope.ColoringType.BG, Color.clear))
            {
                if (GUILayout.Button(
                        new GUIContent("Restored by @HeavenVR ♡", RestorationRepositoryUrl),
                        style))
                {
                    Application.OpenURL(RestorationRepositoryUrl);
                }

                EditorGUIUtility.AddCursorRect(GUILayoutUtility.GetLastRect(), MouseCursor.Link);
            }
        }
    }
}
