using System;

namespace WMS_UnitedTracors_Blazor.Helpers
{
    public static class WibHelper
    {
        public static DateTime Today => Now.Date;
        public static DateTime Now => FromUtc(DateTime.UtcNow);

        public static DateTime FromUtc(DateTime utc) =>
            DateTime.SpecifyKind(utc.AddHours(7), DateTimeKind.Unspecified);
    }
}
