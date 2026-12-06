using System.Collections.Generic;

namespace Journals
{
    public class Settings
    {
        public List<Device> Devices { get; set; }

        /// <summary>
        /// Optional XInput button name for the boost vibration, for example "B".
        /// Leave empty to disable input-based boost detection.
        /// </summary>
        public string BoostButton { get; set; }

        /// <summary>Optional XInput slot for boost input. Defaults to 0.</summary>
        public int BoostControllerIndex { get; set; }


        /// <summary>
        /// Optional. Overrides the Elite Dangerous journal directory.
        /// Defaults to the Windows Saved Games folder for the current user.
        /// </summary>
        public string JournalDirectory { get; set; }

        /// <summary>
        /// Optional. Overrides the Elite Dangerous key bindings directory.
        /// Defaults to %LocalAppData%\Frontier Developments\Elite Dangerous\Options\Bindings.
        /// </summary>
        public string BindingsDirectory { get; set; }

        /// <summary>
        /// Optional. Overrides default rumble (Left/Right 0.0-1.0) per force file for XInput devices.
        /// Key is force file name (e.g. "Dock.ffe", "HullDamage.ffe"). Applied when no per-event override.
        /// </summary>
        public Dictionary<string, ForceFileRumbleEntry> ForceFileRumble { get; set; }
    }

    public class ForceFileRumbleEntry
    {
        public double Left { get; set; } = 0.5;
        public double Right { get; set; } = 0.5;
    }
}
