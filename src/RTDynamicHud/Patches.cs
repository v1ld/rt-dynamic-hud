using System;
using Code.UI.Pointer;
using HarmonyLib;
using Kingmaker.Code.UI.MVVM.View.IngameMenu.PC;
using Kingmaker.Code.UI.MVVM.View.SurfaceCombat.PC;
using Kingmaker.Code.UI.MVVM.VM.Loot;
using Kingmaker.UI.Selection;

namespace RTDynamicHud
{
    /// <summary>
    /// All targets are declared on non-generic classes. The menu views' generic base must not be
    /// patched: Mono shares one method body between its instantiations.
    /// </summary>
    internal static class Patches
    {
        internal static readonly Type[] All =
        {
            typeof(SurfaceHudBound), typeof(MenuBound), typeof(SettingsButtonsBound), typeof(CargoHighlighted),
            typeof(UnitSelected)
        };

        private static void Run(Action<HudController> action)
        {
            try
            {
                if (Main.Controller != null)
                {
                    action(Main.Controller);
                }
            }
            catch (Exception e)
            {
                Main.LogException("Hook failed", e);
            }
        }

        [HarmonyPatch(typeof(SurfaceHUDPCView), "BindViewImplementation")]
        private static class SurfaceHudBound
        {
            private static void Postfix(SurfaceHUDPCView __instance) => Run(c => c.OnHudBound(__instance));
        }

        // The next two also cover the space and processional map screens, which have no surface HUD.
        [HarmonyPatch(typeof(IngameMenuNewPCView), "BindViewImplementation")]
        private static class MenuBound
        {
            private static void Postfix(IngameMenuNewPCView __instance) => Run(c => c.OnMenuBound(__instance));
        }

        [HarmonyPatch(typeof(IngameMenuSettingsButtonPCView), "BindViewImplementation")]
        private static class SettingsButtonsBound
        {
            private static void Postfix(IngameMenuSettingsButtonPCView __instance) => Run(c => c.OnSettingsButtonsBound(__instance));
        }

        /// <summary>
        /// Every way of selecting ends here, once per character: a click in the world, a portrait,
        /// a hotkey, select all, the drag box. It runs again when the same characters are selected
        /// again, and also when the game selects by itself, which the controller filters out.
        /// </summary>
        [HarmonyPatch(typeof(SelectionManagerPC), nameof(SelectionManagerPC.SelectUnit))]
        private static class UnitSelected
        {
            private static void Postfix() => Run(c => c.OnUnitSelected());
        }

        /// <summary>LootVM raises this once, on the menu's cargo button, when loot goes to cargo.</summary>
        [HarmonyPatch(typeof(UIHighlighter), nameof(UIHighlighter.HighlightOnce))]
        private static class CargoHighlighted
        {
            private static void Postfix(string key)
            {
                if (key == LootVM.CargoButtonInMenuHighlighterKey)
                {
                    Run(c => c.OnCargoAdded());
                }
            }
        }
    }
}
