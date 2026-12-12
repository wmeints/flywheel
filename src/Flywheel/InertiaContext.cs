using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// The Inertia state of a single request. Reach it through <see cref="HttpContextExtensions.Inertia"/> to
/// share props, flash data or validation errors from middleware, filters, endpoints and controllers.
/// </summary>
public sealed class InertiaContext
{
    private readonly Dictionary<string, object?> _sharedProps = new(StringComparer.Ordinal);
    private readonly Dictionary<string, object?> _errors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, object?> _flash = new(StringComparer.Ordinal);
    private bool _restored;

    internal InertiaContext(HttpContext httpContext) => Request = InertiaRequest.From(httpContext.Request);

    /// <summary>The Inertia headers of the request.</summary>
    public InertiaRequest Request { get; }

    /// <summary>Props shared with the page rendered for this request.</summary>
    public IReadOnlyDictionary<string, object?> SharedProps => _sharedProps;

    /// <summary>The validation errors and flash data of this request, including those restored after a redirect.</summary>
    public FlashData FlashData => new(_errors, _flash);

    /// <summary>The history encryption setting for this request, or <c>null</c> to use the default.</summary>
    public bool? EncryptHistoryOverride { get; private set; }

    /// <summary>Whether the client clears its encrypted history.</summary>
    public bool ShouldClearHistory { get; private set; }

    /// <summary>Whether the page of this request is rendered on the client only. See <see cref="WithoutSsr"/>.</summary>
    public bool SsrDisabled { get; private set; }

    /// <summary>
    /// The page rendered on the server for this request, or <c>null</c> when it is rendered on the client.
    /// Set before the root view is rendered; custom <see cref="IRootViewRenderer"/>s use it in place of the
    /// empty root element (see <see cref="InertiaHtml.RootElement(PageObject, InertiaOptions, SsrResponse?)"/>).
    /// </summary>
    public SsrResponse? SsrResponse { get; internal set; }

    /// <summary>Shares a prop with the page rendered for this request.</summary>
    public InertiaContext Share(string key, object? value)
    {
        _sharedProps[key] = value;
        return this;
    }

    /// <summary>
    /// Adds flash data. It is sent with the page rendered for this request, or kept for the next request
    /// when this request redirects.
    /// </summary>
    public InertiaContext Flash(string key, object? value)
    {
        _flash[key] = value;
        return this;
    }

    /// <summary>Adds a validation error. Like flash data, errors survive a redirect.</summary>
    public InertiaContext WithError(string field, string message)
    {
        _errors[field] = message;
        return this;
    }

    /// <summary>Adds validation errors. Like flash data, errors survive a redirect.</summary>
    public InertiaContext WithErrors(IEnumerable<KeyValuePair<string, string>> errors)
    {
        foreach (var (field, message) in errors)
        {
            WithError(field, message);
        }

        return this;
    }

    /// <summary>Encrypts (or stops encrypting) this page in the browser history.</summary>
    public InertiaContext EncryptHistory(bool encrypt = true)
    {
        EncryptHistoryOverride = encrypt;
        return this;
    }

    /// <summary>
    /// Renders the page of this request on the client only, for example from middleware for pages that use
    /// browser APIs while rendering.
    /// </summary>
    public InertiaContext WithoutSsr()
    {
        SsrDisabled = true;
        return this;
    }

    /// <summary>Clears the encrypted browser history, for example after logging out.</summary>
    public InertiaContext ClearHistory()
    {
        ShouldClearHistory = true;
        return this;
    }

    /// <summary>
    /// Loads the flash data kept by a previous request from <paramref name="store"/>, once per request.
    /// Loading consumes the stored data, so this only happens when the data is about to be used.
    /// </summary>
    internal async Task RestoreAsync(IFlashStore store, HttpContext context, CancellationToken cancellationToken)
    {
        if (_restored)
        {
            return;
        }

        _restored = true;
        if (await store.LoadAsync(context, cancellationToken).ConfigureAwait(false) is { } stored)
        {
            Restore(stored);
        }
    }

    /// <summary>Restores flash data kept by a previous request. Data added in this request wins.</summary>
    internal void Restore(FlashData data)
    {
        foreach (var (key, value) in data.Errors)
        {
            _errors.TryAdd(key, value);
        }

        foreach (var (key, value) in data.Flash)
        {
            _flash.TryAdd(key, value);
        }
    }
}
