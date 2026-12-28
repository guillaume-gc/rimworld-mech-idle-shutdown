using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Xml.XPath;
using Xunit;

namespace MechIdleShutdown.Tests;

// The XML files refer to classes, defs and textures by name: a mistake there builds without any error, and only shows in
// game. The project file copies these files and the mod's sources next to the tests.
public partial class ModFilesTests
{
    private static readonly string Root = AppContext.BaseDirectory;
    private static readonly string Sources = ReadSources();
    private static readonly List<XElement> Defs = Elements("Defs");

    // The shape of the "Work" mode in the game's think tree, reduced to what the patch looks for. The other work mode checks
    // that the patch leaves it unchanged.
    private const string ThinkTree = """
        <Defs>
          <ThinkTreeDef>
            <defName>Mechanoid</defName>
            <thinkRoot Class="ThinkNode_Priority">
              <subNodes>
                <li Class="ThinkNode_ConditionalWorkMode"><workMode>Work</workMode><subNodes /></li>
                <li Class="ThinkNode_ConditionalWorkMode"><workMode>Escort</workMode><subNodes /></li>
              </subNodes>
            </thinkRoot>
          </ThinkTreeDef>
          <ThinkTreeDef>
            <defName>Other</defName>
            <thinkRoot><subNodes>
              <li Class="ThinkNode_ConditionalWorkMode"><workMode>Work</workMode><subNodes /></li>
            </subNodes></thinkRoot>
          </ThinkTreeDef>
        </Defs>
        """;

    [Fact]
    public void Patch_OnlyTargetsTheWorkModeOfMechs()
    {
        XElement operation = Assert.Single(Elements("Patches"));
        var thinkTree = XDocument.Parse(ThinkTree);

        XElement target = Assert.Single(thinkTree.XPathSelectElements(operation.Element("xpath")!.Value));

        Assert.Equal("Work", target.Parent!.Element("workMode")!.Value);
        Assert.Equal("Mechanoid", target.Ancestors("ThinkTreeDef").Single().Element("defName")!.Value);
    }

    [Fact]
    public void ClassesOfTheModUsedInXml_Exist()
    {
        List<string> classes = Elements("Patches").Concat(Defs)
            .SelectMany(element => element.DescendantsAndSelf())
            .Select(element => element.Attribute("Class")?.Value ?? string.Empty)
            .Where(name => name.StartsWith("MechIdleShutdown.", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(classes);
        Assert.All(classes, name => Assert.Matches($@"\bclass {name.Split('.').Last()}\b", Sources));
    }

    [Fact]
    public void DefsUsedByTheCode_AreTheDefsOfTheMod()
    {
        IEnumerable<string> usedByTheCode = DefField().Matches(Sources).Select(match => match.Groups[1].Value);
        Assert.Equal(DefNames().Order(), usedByTheCode.Order());
    }

    [Fact]
    public void Textures_Exist()
    {
        List<string> paths = Defs.SelectMany(def => def.Descendants("texPath")).Select(path => path.Value).ToList();

        Assert.NotEmpty(paths);
        Assert.All(paths, path => Assert.True(File.Exists(Path.Combine(Root, "Textures", path + ".png")), $"{path} is missing."));
    }

    // English is not listed: its texts are in the defs themselves.
    [Theory]
    [InlineData("French")]
    public void Defs_AreTranslated(string language)
    {
        List<XElement> translations = Elements(Path.Combine("Languages", language, "DefInjected"));

        Assert.Equal(
            DefNames().SelectMany(name => new[] { $"{name}.description", $"{name}.label" }).Order(),
            translations.Select(text => text.Name.LocalName).Order());
        Assert.All(translations, text => Assert.False(string.IsNullOrWhiteSpace(text.Value), $"{text.Name} is empty."));
    }

    private static IEnumerable<string> DefNames() => Defs.Select(def => def.Element("defName")!.Value);

    private static List<XElement> Elements(string folder) =>
        Directory.GetFiles(Path.Combine(Root, folder), "*.xml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Root!.Elements())
            .ToList();

    private static string ReadSources() =>
        string.Concat(Directory.GetFiles(Path.Combine(Root, "ModSources"), "*.cs", SearchOption.AllDirectories)
            .Select(File.ReadAllText));

    [GeneratedRegex(@"public static \w+Def (\w+);")]
    private static partial Regex DefField();
}
