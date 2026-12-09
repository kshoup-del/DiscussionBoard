using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Services;

public sealed class BoardEditorFilter : IAsyncPageFilter
{
    internal const string HtmlField = "__BoardEditorHtml";
    internal static readonly object PendingKey = new();
    internal sealed record Pending(string Name, string Stored, string? Html, bool Valid);

    internal static bool BoardPage(string? page) =>
        new[] { "/Discussions/", "/Discussion/", "/Threads/", "/Thread/", "/Posts/", "/Post/" }
            .Any(prefix => page?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true);

    // Find the server-declared bound Content field, e.g. Input.Content. The request never chooses an arbitrary property to write.
    private static (PropertyInfo Root, PropertyInfo? Child, string Name)? FindContent(Type type)
    {
        foreach (var root in type.GetProperties())
        {
            var binding = root.GetCustomAttribute<BindPropertyAttribute>();
            if (binding == null) continue;
            var name = binding.Name ?? root.Name;
            if (root.Name == "Content" && root.PropertyType == typeof(string) && root.CanWrite)
                return (root, null, name);
            var child = root.PropertyType.GetProperty("Content");
            if (child?.PropertyType == typeof(string) && child.CanWrite)
                return (root, child, name + ".Content");
        }
        return null;
    }

    public async Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
    {
        var request = context.HttpContext.Request;
        if (!BoardPage(context.ActionDescriptor.ViewEnginePath) || !HttpMethods.IsPost(request.Method)
            || !request.HasFormContentType) return;

        var target = FindContent(context.HandlerInstance.GetType());
        if (target is null) return;
        var name = target.Value.Name;
        var form = await request.ReadFormAsync();
        if (!form.ContainsKey(name) && !form.ContainsKey(HtmlField)) return;

        string plain = form[name].ToString();
        string? html = form.ContainsKey(HtmlField) ? form[HtmlField].ToString() : null;
        var body = BoardBodySanitizer.Prepare(plain, html, int.MaxValue);
        if (body == null || form[name].Count > 1 || form[HtmlField].Count > 1)
        {
            context.HttpContext.Items[PendingKey] = new Pending(name, "", null, false);
            return;
        }

        // Run the existing required/length validators on text extracted by the server.
        // The hidden plain-text value a browser submits cannot override the sanitized body.
        var fields = form.ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
        fields[name] = body.Text;
        request.Form = new FormCollection(fields, form.Files);
        var stored = body.Html == null ? BoardBody.StorePlain(body.Text) : BoardBody.RichPrefix + body.Html;
        context.HttpContext.Items[PendingKey] = new Pending(name, stored, body.Html, true);
    }

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        if (context.HttpContext.Items[PendingKey] is Pending pending)
        {
            if (!pending.Valid)
                context.ModelState.AddModelError(pending.Name, "Enter visible text within the allowed length.");
            else if (context.ModelState.IsValid)
            {
                var field = FindContent(context.HandlerInstance.GetType())!.Value;
                if (field.Child == null)
                    field.Root.SetValue(context.HandlerInstance, pending.Stored);
                else if (field.Root.GetValue(context.HandlerInstance) is { } input)
                    field.Child.SetValue(input, pending.Stored);
                else
                    context.ModelState.AddModelError(pending.Name, "The submitted content could not be read.");
            }
        }
        // The existing handler still makes every authorization, target, validation and save decision.
        await next();
    }
}
