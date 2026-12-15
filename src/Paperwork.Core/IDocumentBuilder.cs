using Paperwork.Generation;
using Scryber;
using Scryber.Components;
using Scryber.Styles;

namespace Paperwork
{
    /// <summary>
    /// Fluent builder for constructing and generating a Paperwork PDF document.
    /// Use <see cref="IPaperworkFactory.NewDocument"/> to obtain an instance.
    /// </summary>
    public interface IDocumentBuilder
    {
        
        
        // ── Layout ────────────────────────────────────────────────────────────

        /// <summary>Adds an inline HTML/XHTML layout string.</summary>
        IDocumentBuilder WithLayout(string htmlContent, string name = "main");

        /// <summary>Reads a layout from a stream.</summary>
        IDocumentBuilder WithLayout(Stream stream, string name = "main");

        /// <summary>
        /// Adds a named component. If <paramref name="name"/> matches the main layout name
        /// (default <c>"main"</c>) and the component is a <see cref="Document"/>, it is used as
        /// the root document. All named components are exposed as <c>$layouts</c> in the document
        /// params, so the main template can reference partials via
        /// <c>{{$layouts["myPartial"]}}</c> or <c>{{$layouts.myPartial}}</c>
        /// </summary>
        IDocumentBuilder WithLayout(IComponent component, string name = "main");

        /// <summary>Reads a layout from the local filesystem.</summary>
        IDocumentBuilder WithLayoutFile(string filePath, string name = "main");

        /// <summary>Fetches a layout from a remote URL at generation time.</summary>
        IDocumentBuilder WithLayoutUrl(string url, string name = "main", string? auth = null);

        // ── Styles ────────────────────────────────────────────────────────────

        /// <summary>Adds an inline CSS string.</summary>
        IDocumentBuilder WithStyle(string cssContent, string? name = null, string? format = null);

        /// <summary>Reads CSS from a stream.</summary>
        IDocumentBuilder WithStyle(Stream stream, string? name = null);

        /// <summary>Injects a pre-built Scryber <see cref="StyleGroup"/> directly into the document.</summary>
        IDocumentBuilder WithStyle(StyleGroup group, string? name = null);

        /// <summary>Reads CSS from the local filesystem.</summary>
        IDocumentBuilder WithStyleFile(string filePath, string? name = null);

        /// <summary>Fetches CSS from a remote URL at generation time.</summary>
        IDocumentBuilder WithStyleUrl(string url, string? name = null, string? auth = null, string? format = null);

        // ── Data ──────────────────────────────────────────────────────────────

        /// <summary>Adds a named data object as an inline JSON string.</summary>
        IDocumentBuilder WithData(string name, string jsonContent, string? format = null);

        /// <summary>Reads JSON data from a stream.</summary>
        IDocumentBuilder WithData(string name, Stream stream);

        /// <summary>Sets a named data parameter to any object value, set directly on <c>doc.Params</c>.</summary>
        IDocumentBuilder WithData(string name, object data);

        /// <summary>Reads JSON data from the local filesystem.</summary>
        IDocumentBuilder WithDataFile(string name, string filePath);

        /// <summary>Fetches JSON data from a remote URL at generation time.</summary>
        IDocumentBuilder WithDataUrl(string name, string url, string? auth = null, string? format = null);

        // ── Fields (fields[]) ─────────────────────────────────────────────────

        /// <summary>
        /// Sets a field value, accessible in templates as <c>$fields['id']</c> or <c>$fields.id</c>.
        /// Adds both a template default and a runtime override so the value is
        /// always available regardless of what the template config declares.
        /// </summary>
        IDocumentBuilder WithField(string id, string value, string type = "string");

        /// <inheritdoc cref="WithField"/>
        [Obsolete("Use WithField instead.")]
        IDocumentBuilder WithParameter(string id, string value, string type = "string");

        // ── Render options ────────────────────────────────────────────────────

        /// <summary>Uses Scryber's async render path (default: false).</summary>
        IDocumentBuilder UseAsync(bool useAsync = true);

        /// <summary>
        /// Sets the trace log level, appended to the end of the document. The default,
        /// <see cref="PaperworkRequestLogOption.Template"/>, uses the template's own setting.
        /// </summary>
        IDocumentBuilder WithLogLevel(PaperworkRequestLogOption level);

        // ── Security ──────────────────────────────────────────────────────────

        /// <summary>
        /// Sets the document security - what the reader may still do (anything not in
        /// <see cref="Paperwork.Generation.v1.TemplateSecurity.Allow"/> is restricted), with 128bit
        /// encryption and a new random owner password for each document.
        /// </summary>
        IDocumentBuilder WithSecurity(Paperwork.Generation.v1.TemplateSecurity security);

        /// <summary>
        /// Sets the password needed to open the document. If no security has been set,
        /// the document is encrypted with everything else allowed.
        /// </summary>
        IDocumentBuilder WithUserPassword(string password);

        // ── Authentication ────────────────────────────────────────────────────

        /// <summary>
        /// Adds a named token to the request, for the services that load the template's content
        /// and data - e.g. <c>WithAuthToken("Firebase", idToken)</c> for private assets. A blank
        /// token adds nothing, and adding the same name again replaces the earlier token.
        /// </summary>
        IDocumentBuilder WithAuthToken(string name, string? token);

        // ── Form data ─────────────────────────────────────────────────────────

        /// <summary>
        /// Carries the field values the document was made from inside the PDF itself, as an
        /// embedded file. Nothing is drawn on any page, but the file is listed in a reader's
        /// attachments panel and travels with the document wherever it goes - there is no way
        /// to hide it, and that is on purpose.
        /// </summary>
        /// <param name="source">What identifies the template, recorded so the answers can be matched back to it.</param>
        /// <param name="version">The template's version, recorded alongside the source.</param>
        /// <param name="fileName">The name the attached file is given. Defaults to paperwork-answers.json.</param>
        /// <param name="description">The description shown beside the file. Defaults to a plain sentence saying what it is.</param>
        /// <remarks>
        /// Built in code there is no form to fill in, so every field is the caller's own and all of
        /// them are attached. A published template is the other way round - most of its fields were
        /// set by its designer - so it attaches only what someone filling it in can change. Pass a
        /// <see cref="Paperwork.Generation.v1.TemplateFormData"/> with its Fields set to choose.
        /// </remarks>
        IDocumentBuilder WithFormData(string? source = null, string? version = null, string? fileName = null, string? description = null);

        /// <summary>
        /// Sets the form data for the document in full - see <see cref="WithFormData(string?, string?, string?, string?)"/>.
        /// </summary>
        IDocumentBuilder WithFormData(Paperwork.Generation.v1.TemplateFormData formData);

        // ── Terminal operations ───────────────────────────────────────────────

        /// <summary>Generates the document and returns the full <see cref="PaperworkResult"/>.</summary>
        Task<PaperworkResult> BuildAsync();

        /// <summary>Generates the document and returns the raw PDF bytes.</summary>
        Task<byte[]> BuildBytesAsync();

        /// <summary>Generates the document and writes the PDF to <paramref name="outputPath"/>.</summary>
        Task SaveAsync(string outputPath);

        /// <summary>Generates the document and writes the PDF to the <paramref name="output"/> stream.</summary>
        Task SaveAsync(Stream output);
    }
}
