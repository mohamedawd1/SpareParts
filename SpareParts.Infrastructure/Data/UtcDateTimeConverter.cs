using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Text;

namespace SpareParts.Infrastructure.Data
{
    public static class UtcDateTimeConverter
    {
        // Converts on WRITE: ensures we always persist UTC.
        // Converts on READ:  forces Kind=Utc on whatever comes back
        //                     from the database (which has no Kind).
        public static readonly ValueConverter<DateTime, DateTime> Instance = new(
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
        );

        // Same converter but for nullable DateTime columns
        public static readonly ValueConverter<DateTime?, DateTime?> NullableInstance = new(
            v => v.HasValue
                ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : v.Value.ToUniversalTime())
                : v,
            v => v.HasValue
                ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)
                : v
        );
    }
}
