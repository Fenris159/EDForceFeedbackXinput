using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using SharpDX.XInput;

namespace Journals
{
    /// <summary>
    /// Emits an approximate boost event from an explicitly configured XInput button.
    /// Elite's journal does not confirm whether the boost succeeded.
    /// </summary>
    internal sealed class BoostInputMonitor : IDisposable
    {
        private readonly Controller controller;
        private readonly GamepadButtonFlags button;
        private readonly string statusPath;
        private readonly Action onBoost;
        private readonly ILogger logger;
        private Timer timer;
        private int polling;
        private bool held;
        private bool chord;
        private volatile bool disposed;

        private BoostInputMonitor(Controller controller, GamepadButtonFlags button,
            string statusPath, Action onBoost, ILogger logger)
        {
            this.controller = controller;
            this.button = button;
            this.statusPath = statusPath;
            this.onBoost = onBoost;
            this.logger = logger;
        }

        public static BoostInputMonitor TryStart(string buttonName, int userIndex,
            string statusPath, Action onBoost, ILogger logger)
        {
            GamepadButtonFlags button;
            if (userIndex < 0 || userIndex > 3
                || !Enum.TryParse(buttonName, true, out button)
                || (int)button == 0 || (((int)button & ((int)button - 1)) != 0))
            {
                logger.LogWarning("Invalid BoostButton or BoostControllerIndex; boost rumble is disabled.");
                return null;
            }

            var monitor = new BoostInputMonitor(new Controller((UserIndex)userIndex),
                button, statusPath, onBoost, logger);
            monitor.timer = new Timer(monitor.Poll, null, 0, 25);
            return monitor;
        }

        private void Poll(object state)
        {
            if (disposed || Interlocked.Exchange(ref polling, 1) != 0)
                return;
            try
            {
                if (!IsGameForeground() || !controller.IsConnected)
                {
                    held = false;
                    chord = false;
                    return;
                }

                var buttons = controller.GetState().Gamepad.Buttons;
                bool down = (buttons & button) != 0;
                if (down && (buttons & ~button) != 0)
                    chord = true;

                if (held && !down && !chord && IsNormalFlight())
                    onBoost();

                if (!down)
                    chord = false;
                held = down;
            }
            catch (Exception ex)
            {
                logger.LogDebug("Boost input could not be read: {Message}", ex.Message);
            }
            finally
            {
                Volatile.Write(ref polling, 0);
            }
        }

        private bool IsNormalFlight()
        {
            if (!File.Exists(statusPath)
                || DateTime.UtcNow - File.GetLastWriteTimeUtc(statusPath) > TimeSpan.FromSeconds(10))
                return false;

            var status = JObject.Parse(File.ReadAllText(statusPath));
            long flags = status.Value<long?>("Flags") ?? 0;
            long flags2 = status.Value<long?>("Flags2") ?? 0;
            int focus = status.Value<int?>("GuiFocus") ?? -1;
            const long dockedLandedSupercruise = (1L << 0) | (1L << 1) | (1L << 4);
            const long shipOrFighter = (1L << 24) | (1L << 25);
            const long onFoot = 1L << 0;
            return focus == 0 && (flags & shipOrFighter) != 0
                && (flags & dockedLandedSupercruise) == 0 && (flags2 & onFoot) == 0;
        }

        private static bool IsGameForeground()
        {
            var title = new StringBuilder(512);
            GetWindowText(GetForegroundWindow(), title, title.Capacity);
            return title.ToString().StartsWith("Elite - Dangerous", StringComparison.OrdinalIgnoreCase);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder text, int length);

        public void Dispose()
        {
            disposed = true;
            if (timer != null) timer.Dispose();
        }
    }
}
