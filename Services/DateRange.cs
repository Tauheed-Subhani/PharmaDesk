namespace PharmaDesk.Services;

// Turns the two dates typed in a filter ("from" and "to", whole days) into a UTC range.
// Times in the database are UTC, but people think in local days.
public static class DateRange
{
    // The range starts at the beginning of the "from" day and ends at the END of the "to" day.
    // The end is exclusive (everything before the start of the next day).
    public static (DateTime? FromUtc, DateTime? ToUtcExclusive) ToUtc(DateTime? from, DateTime? to)
    {
        DateTime? fromUtc = from.HasValue
            ? DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Local).ToUniversalTime()
            : null;

        DateTime? toUtc = to.HasValue
            ? DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime()
            : null;

        return (fromUtc, toUtc);
    }
}
