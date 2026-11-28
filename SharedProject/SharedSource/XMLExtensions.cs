using System.Xml.Linq;
using System.Xml.XPath;

namespace DSSIFactionCraft;

internal static class XMLExtensions
{
    public static List<XElement> XPathSelectElements(XElement submarineElement, string xpath)
        => [.. submarineElement.XPathSelectElements(xpath)];
}
