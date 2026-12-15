using UnityEngine;

namespace UponHeavyTides.Core
{
    public static class GameState
    {
        public static bool HasHelpedHermitCrab { get; set; } = true;
        public static bool HasShellShield { get; set; } = true;
        public static bool ShellShieldBroken { get; set; } = false;
        public static bool HasLightAbility { get; set; } = true;
        public static bool HasPowerStrike { get; set; } = false;
        public static bool ProtectedSchoolOfFish { get; set; } = true;
        public static bool BringCrabToLevel2 { get; set; } = true;

        public static void ResetLevel2CombatState()
        {
            ShellShieldBroken = false;
            HasPowerStrike = false;
            ProtectedSchoolOfFish = true;
        }
    }
}
