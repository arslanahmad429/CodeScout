using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CodeScoutWeb.TagHelpers;

/// <summary>
/// Custom Tag Helper #1 (Submission 3 Requirement #5: Tag Helpers)
/// Usage: &lt;scout-status-badge status="@Model.Status"&gt;&lt;/scout-status-badge&gt;
/// Renders a semantic contract health status badge with icon.
/// </summary>
[HtmlTargetElement("scout-status-badge")]
public class ScoutStatusBadgeTagHelper : TagHelper
{
    [HtmlAttributeName("status")]
    public string Status { get; set; } = "Healthy";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Status.Equals("Healthy", StringComparison.OrdinalIgnoreCase))
        {
            output.Attributes.SetAttribute("class", "badge rounded-pill bg-success-subtle text-success border border-success-subtle px-2 py-1 font-mono");
            output.Content.SetHtmlContent("<i class=\"bi bi-check2-circle me-1\"></i>Healthy");
        }
        else if (Status.Equals("Drifting", StringComparison.OrdinalIgnoreCase))
        {
            output.Attributes.SetAttribute("class", "badge rounded-pill bg-warning-subtle text-warning border border-warning-subtle px-2 py-1 font-mono");
            output.Content.SetHtmlContent("<i class=\"bi bi-exclamation-triangle me-1\"></i>Drifting");
        }
        else
        {
            output.Attributes.SetAttribute("class", "badge rounded-pill bg-danger-subtle text-danger border border-danger-subtle px-2 py-1 font-mono");
            output.Content.SetHtmlContent("<i class=\"bi bi-shield-slash me-1\"></i>Review Req.");
        }
    }
}

/// <summary>
/// Custom Tag Helper #2 (Submission 3 Requirement #5: Tag Helpers)
/// Usage: &lt;scout-severity-pill severity="@rule.Severity"&gt;&lt;/scout-severity-pill&gt;
/// Renders a styled invariant rule severity badge.
/// </summary>
[HtmlTargetElement("scout-severity-pill")]
public class ScoutSeverityPillTagHelper : TagHelper
{
    [HtmlAttributeName("severity")]
    public string Severity { get; set; } = "Critical";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (Severity.Equals("Critical", StringComparison.OrdinalIgnoreCase))
        {
            output.Attributes.SetAttribute("class", "badge bg-danger-subtle text-danger border border-danger-subtle font-mono");
            output.Content.SetHtmlContent("<i class=\"bi bi-octagon-fill me-1\"></i>Critical");
        }
        else if (Severity.Equals("Breaking", StringComparison.OrdinalIgnoreCase))
        {
            output.Attributes.SetAttribute("class", "badge bg-warning-subtle text-warning border border-warning-subtle font-mono");
            output.Content.SetHtmlContent("<i class=\"bi bi-lightning-fill me-1\"></i>Breaking");
        }
        else
        {
            output.Attributes.SetAttribute("class", "badge bg-info-subtle text-info border border-info-subtle font-mono");
            output.Content.SetHtmlContent("<i class=\"bi bi-info-circle-fill me-1\"></i>Warning");
        }
    }
}
