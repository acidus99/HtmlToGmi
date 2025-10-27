using System;
using System.Collections.Generic;
using System.Linq;
using AngleSharp.Dom;
using AngleSharp.Html;
using AngleSharp.Html.Dom;
using HtmlToGmi.Models;

namespace HtmlToGmi.Html;

public class ImageParser : AbstractParser
{
    //older sites using non-native lazy loading will have source as a data-src attribute
    private static readonly string[] ImgSourceAttributes = { "data-src", "data-lazy-src", "src" };

    /// <summary>
    /// Our 't select image sources larger than this width in pixels
    /// </summary>
    private const int DefaultMaxPerferredWidth = 2048;
    
    public ImageParser(Uri baseUrl = null)
        : base(baseUrl)
    {
    }

    public string DefaultCaption { get; set; } = "Article Image";

    /// <summary>
    /// If possible, don't select a source larger than this width. Images that exceed this width will still be
    /// considered if no other image options are found
    /// </summary>
    public int MaxPreferredWidth { get; set; } = DefaultMaxPerferredWidth;

    /// <summary>
    ///     Attempts to parse an IMG tag into an ImageLink
    ///     URL is resolved from the src attribute
    ///     Caption comes from the alt or title attribute
    /// </summary>
    /// <param name="img"></param>
    /// <returns></returns>
    public ImageLink ParseImg(IHtmlImageElement img)
    {
        var url = GetImageUrl(img);
        //if we can't get a valid URL, just stop
        if (url == null) return null;
        return new ImageLink
        {
            Caption = GetCaptionForImage(img),
            IsMap = IsImageMap(img),
            Source = url
        };
    }

    /// <summary>
    ///     Attempts to convert a FIGURE tag into a Image, using
    ///     the IMG tag for the image, and the FIGCAPTION tag, img alt, or img title
    ///     as the caption
    /// </summary>
    /// <param name="figure"></param>
    /// <returns></returns>
    public ImageLink ParseFigure(HtmlElement figure)
    {
        var img = figure.QuerySelector("img") as IHtmlImageElement;
        //can't find an image? Nothing we can do
        if (img == null) return null;

        var url = GetImageUrl(img);
        //no link? nothing I can do
        if (url == null) return null;

        return new ImageLink
        {
            Caption = GetCaptionForFigure(figure, img),
            IsMap = IsImageMap(img),
            Source = url
        };
    }

    private bool IsImageMap(IHtmlImageElement img)
    {
        return img.UseMap?.Length > 0;
    }

    /// <summary>
    ///     Uses text, or default text, if text not present
    /// </summary>
    /// <param name="s"></param>
    /// <param name="defaultVal"></param>
    /// <returns></returns>
    private string CaptionOrDefault(string s)
    {
        return s.Length > 0 ? s : DefaultCaption;
    }

    /// <summary>
    ///     Attempts to get a caption for an image from the alt or title attribute
    /// </summary>
    /// <param name="img"></param>
    /// <returns></returns>
    private string GetCaptionForImage(IElement img)
    {
        var caption = img.GetAttribute("alt")?.Trim() ?? "";
        if (string.IsNullOrEmpty(caption)) caption = img.GetAttribute("title")?.Trim() ?? "";
        caption = NormalizeHtmlText(caption);

        return CaptionOrDefault(caption);
    }

    private string GetCaptionForFigure(HtmlElement figure, IElement img)
    {
        //look for a figcaption
        var caption = NormalizeText(figure.QuerySelector("figcaption")?.TextContent ?? "");

        if (caption != "") return CaptionOrDefault(caption);

        //if we didn't get it, fallback to a caption from img tag attributes
        return caption = GetCaptionForImage(img);
        ;
    }

    
    /// <summary>
    ///     Gets the fully qualified URL that points to the source of the image
    ///     Checks different attributes used to store img URLs and attempts to resolve an absolute URL.
    /// </summary>
    private Uri GetImageUrl(IHtmlImageElement img)
    {
        if (img == null)
            return null;
        
        // If srcset exists, choose the best candidate
        Uri bestFromSrcset = PickBestFromSrcset(img);
        if (bestFromSrcset != null)
            return bestFromSrcset;

        //otherwise fall back to legacy lazyload attributes, then src
        foreach (var attrib in ImgSourceAttributes)
        {
            if (img.HasAttribute(attrib))
            {
                Uri url = CreateHttpUrl(img.GetAttribute(attrib));
                if (url != null)
                    return url;
            }
        }

        return null;
    }

    /// <summary>
    /// Evaluates candidates 
    /// </summary>
    /// <param name="img"></param>
    /// <returns></returns>
    private Uri PickBestFromSrcset(IHtmlImageElement img)
    {
        if (string.IsNullOrWhiteSpace(img.SourceSet))
            return null;
        
        // Parse candidates like: "img-320.jpg 320w, img-2x.jpg 2x, img.jpg"
        var candidates = new List<(Uri url, int width, double density)>();

        foreach (SourceSet.ImageCandidate entry in SourceSet.Parse(img.SourceSet))
        {
            //if the url doesn't resolve down to an HTTP URL, it's not a candidate
            Uri url = CreateHttpUrl(entry.Url);
            if (url == null)
            {
                continue;
            }

            int width = 0;
            double density = 0;
            
            if (entry.Descriptor?.Length >= 2)
            {
                var d =entry.Descriptor;
                if (d.EndsWith("w", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(d[..^1], out var w))
                {
                    //if the width of this candidate exceeds our max perferred, it will still be considered
                    //but ranked last with a width of 0
                    if (width <= MaxPreferredWidth)
                    {
                        width = w;
                    }
                }
                else if (d.EndsWith("x", StringComparison.OrdinalIgnoreCase) &&
                         double.TryParse(d[..^1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x))
                {
                    density = x;
                }
            }

            candidates.Add((url, width, density));
        }

        if (candidates.Count == 0)
            return null;

        // Prefer width descriptors if any exist; otherwise use the highest density
        return candidates.Where(c => c.width > 0)
                   .OrderByDescending(c => c.width)
                   .Select(c => c.url)
                   .FirstOrDefault()
               ?? candidates.OrderByDescending(c => c.density)
                   .Select(c => c.url)
                   .FirstOrDefault();
    }

    public static bool IsSpacerImage(IHtmlImageElement img)
    {
        //we look for >0 because img tags without a specified width/height return 0
        if ((img.DisplayWidth > 0 && img.DisplayWidth < 7) ||
            (img.DisplayHeight > 0 && img.DisplayHeight < 7))
            return true;

        var src = img.Source?.ToLower() ?? "";
        if (src.Contains("spacer.") || src.Contains("1x1.")) return true;
        return false;
    }
}