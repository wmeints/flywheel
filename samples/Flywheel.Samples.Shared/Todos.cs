using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;

namespace Flywheel.Samples.Shared;

public sealed record Todo(int Id, string Title, bool Done);

/// <summary>What the create form posts.</summary>
public sealed class TodoInput
{
    [Required(ErrorMessage = "Please enter a title.")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "The title must be between 3 and 80 characters.")]
    public string? Title { get; set; }
}

/// <summary>A tiny in-memory store so the samples need no database.</summary>
public sealed class TodoStore
{
    private readonly ConcurrentDictionary<int, Todo> _todos = new();
    private int _nextId;

    public TodoStore()
    {
        Add("Read the Inertia.js protocol");
        Add("Render a page from ASP.NET Core");
        Toggle(1);
    }

    public IReadOnlyList<Todo> All() => [.. _todos.Values.OrderBy(t => t.Id)];

    public Todo Add(string title)
    {
        var todo = new Todo(Interlocked.Increment(ref _nextId), title, false);
        _todos[todo.Id] = todo;
        return todo;
    }

    public bool Toggle(int id)
    {
        if (!_todos.TryGetValue(id, out var todo))
        {
            return false;
        }

        _todos[id] = todo with { Done = !todo.Done };
        return true;
    }

    public bool Remove(int id) => _todos.TryRemove(id, out _);

    /// <summary>Pretends to be an expensive query, to show off deferred props.</summary>
    public async Task<TodoStats> StatsAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(600), cancellationToken);
        var all = All();
        return new TodoStats(all.Count, all.Count(t => t.Done));
    }
}

public sealed record TodoStats(int Total, int Done);
