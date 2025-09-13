using System;
using System.Linq;
using AngleSharp.Dom;
using HtmlToGmi.Models;

namespace HtmlToGmi.Html;

/// <summary>
///     Extracts meta data from the HTML
/// </summary>
public class MetaDataParser : AbstractParser
{
    private readonly IElement head;

    private OpenGraphData openGraph;

    public MetaDataParser(Uri htmlUrl, IElement head)
        : base(htmlUrl)
    {
        this.head = head;
    }

    public HtmlMetaData GetMetaData()
    {
        if (head != null)
        {
            openGraph = new OpenGraphData(head);
            return new HtmlMetaData
            {
                FeedUrl = FindFeedUrl(),
                MetaTitle = GetMetaTitle(),

                OpenGraphDescription = NormalizeHtmlText(openGraph.Description),
                OpenGraphImage = CreateHttpUrl(openGraph.Image),
                OpenGraphTitle = NormalizeHtmlText(openGraph.Title),
                OpenGraphSiteName = NormalizeHtmlText(openGraph.SiteName),
                OpenGraphType = NormalizeHtmlText(openGraph.Type).ToLower()
            };
        }

        return new HtmlMetaData();
    }

    private string GetMetaTitle()
    {
        return NormalizeHtmlText(head.QuerySelector("title")?.TextContent);
    }

    private Uri FindFeedUrl()
    {
        var link = head.QuerySelectorAll("link")
            .Where(x => x.GetAttribute("rel") == "alternate" &&
                        x.HasAttribute("href") &&
                        (x.GetAttribute("type") == "application/rss+xml" ||
                         x.GetAttribute("type") == "application/atom+xml") &&
                        !(x.GetAttribute("title") ?? "").ToLower().Contains("comment"))
            .FirstOrDefault();

        return link != null ? CreateHttpUrl(link.GetAttribute("href")) : null;
    }


    private class OpenGraphData
    {
        public OpenGraphData(IElement head)
        {
            foreach (var element in head.QuerySelectorAll("meta[property]"))
            {
                var content = element.GetAttribute("content") ?? "";

                switch (element.GetAttribute("property").ToLower())
                {
                    case "og:image":
                        Image = content;
                        break;
                    case "og:site_name":
                        SiteName = content;
                        break;
                    case "og:title":
                        Title = content;
                        break;
                    case "og:type":
                        Type = content;
                        break;
                    case "og:description":
                        Description = content;
                        break;
                }
            }
        }

        public string Title { get; }
        public string Type { get; }
        public string Image { get; }
        public string SiteName { get; }
        public string Description { get; }
    }
}