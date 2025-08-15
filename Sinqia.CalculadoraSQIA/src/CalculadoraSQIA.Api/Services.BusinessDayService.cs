namespace CalculadoraSQIA.Api.Services;

public class BusinessDayService
{
    public bool IsBusinessDay(DateOnly d) => d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday;

    public DateOnly PreviousBusinessDay(DateOnly d)
    {
        var x = d.AddDays(-1);
        while (!IsBusinessDay(x)) x = x.AddDays(-1);
        return x;
    }

    public IEnumerable<DateOnly> BusinessDaysExclusive(DateOnly startInclusive, DateOnly endExclusive)
    {
        var d = startInclusive;
        while (d < endExclusive)
        {
            if (IsBusinessDay(d)) yield return d;
            d = d.AddDays(1);
        }
    }
}
