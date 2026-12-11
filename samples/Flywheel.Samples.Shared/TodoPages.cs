namespace Flywheel.Samples.Shared;

/// <summary>The page props of the samples, shared by the MVC and minimal API flavours.</summary>
public static class TodoPages
{
    public static object Home(TodoStore store) => new
    {
        ServerTime = DateTimeOffset.Now.ToString("HH:mm:ss"),
        Stats = Inertia.Defer(store.StatsAsync),
    };

    public static object Index(TodoStore store) => new { Todos = store.All() };
}
