using System;
using System.Collections.Generic;
using System.Linq;

namespace HtmlToGmi.Models;

public class LinkCollection
{
    private int counter;

    private readonly Dictionary<Uri, Hyperlink> links = new();

    private readonly Dictionary<string, bool> seenText = new();
    public int Count => links.Count;

    public void AddLink(Hyperlink link)
    {
        AddLink(link.Url, link.Text, link.IsExternal);
    }

    public void AddLink(Uri url, string linkText, bool isExternal)
    {
        var normalized = linkText?.ToLower() ?? "";

        //does this Url already exist?
        if (!ContainsUrl(url))
        {
            //has this link text already been used?
            if (!seenText.ContainsKey(normalized))
            {
                seenText.Add(normalized, true);
                //add it
                counter++;
                links.Add(url, new Hyperlink
                {
                    Text = linkText,
                    Url = url,
                    OrderDetected = counter,
                    IsExternal = isExternal
                });
            }
        }
        else if (linkText.Length > 0 && !seenText.ContainsKey(normalized))
        {
            //URL already exists, but link text doesn't.
            //so is this link text "better" that what we are using?
            if (links[url].Text.Length < linkText.Length)
            {
                links[url].Text = linkText;
                seenText.Add(normalized, true);
            }
        }
    }

    public void AddLinks(IEnumerable<Hyperlink> links)
    {
        foreach (var link in links) AddLink(link);
    }

    public bool ContainsUrl(Uri url)
    {
        return links.ContainsKey(url);
    }

    public void RemoveLinks(List<Hyperlink> linksToRemove)
    {
        linksToRemove.ForEach(x => links.Remove(x.Url));
    }

    public List<Hyperlink> GetLinks()
    {
        return links.Values.OrderBy(x => x.OrderDetected).ToList();
    }
}