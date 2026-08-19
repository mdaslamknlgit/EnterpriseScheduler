// Browser timezone helpers used by MPC.Scheduler.Blazor.
// Referenced automatically as: _content/MPC.Scheduler.Blazor/mpc-scheduler.js
(function () {
    // Positive-East offset in minutes (e.g. IST = 330, CST = -360).
    // JS getTimezoneOffset() is inverted, so we negate it.
    window.getLocalTimeZoneOffsetMinutes = function () {
        return -new Date().getTimezoneOffset();
    };

    window.getLocalTimeZoneName = function () {
        try {
            return Intl.DateTimeFormat().resolvedOptions().timeZone || "";
        } catch (e) {
            return "";
        }
    };
})();
