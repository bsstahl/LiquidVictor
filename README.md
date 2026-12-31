# LiquidVictor

**A media tracking and aggregation system that can be used to build presentations.**

## Code of Conduct

All contributors and users are expected to follow the [Strict Accountability Policy](CODE_OF_CONDUCT.md).

The goal of *LiquidVictor* is to make building presentations easier.  Many presentations need to 
evolve over time but often use assets from previous versions or even other presentations. 
If presentation assets can be organized and tracked so that the basic structure of presentations 
can be put together by selecting and ordering these existing assets, it would make creating 
and maintaining these presentations much easer.

* Assets that could be tracked include:
  * Slide content
  * Images
  * Charts and graphs
  * Links and their thumbnails
  * Code samples

* Some key features of the system may be:
  * Generate presentations in multiple formats and with different themes and aspect ratios
  * Export presentations to Jupyter Notebook (`.ipynb`) format with RISE slideshow metadata
  * Allow the regeneration of all presentations containing a slide or image when that asset changes
  * Support the labeling of states so that a presentation can be regenerated as it was at a particular point in time
  * Render LaTeX mathematical expressions in slide content using MathJax

## Shared SpeakerOps Contract

This repository is part of the SpeakerOps product family and must respect the system-level architecture contract defined in the canonical master repository at ../SpeakerOps/.

The authoritative governance documents are:

* [../SpeakerOps/docs/ADRs.md](../SpeakerOps/docs/ADRs.md)
* [../SpeakerOps/docs/Integration-Strategy.md](../SpeakerOps/docs/Integration-Strategy.md)

These documents define the cross-product rules that apply across all products in the family, including:

* product boundaries and ownership
* stable identity-based references between products
* controlled and extensible shared vocabularies
* rules for storage and repository abstraction
* the requirement that local product docs remain product-local and not supersede the shared system contract

This repository may define its own local implementation detail, schema, and workflow documentation, but it must not contradict or replace the shared SpeakerOps rules. Any change that affects cross-product contracts, vocabulary, identity semantics, or storage boundaries must be reflected in the canonical SpeakerOps documents and reviewed against the shared contract before it is treated as accepted behavior.

In short: local product autonomy is preserved, but product autonomy does not permit violating the shared SpeakerOps architecture and integration contract.

## Features

### Variant-Aware SlideDecks

A single SlideDeck can define an ordered sequence of slide and block includes for multiple presentation variants. Add `ExcludeIf` to an include occurrence to omit that occurrence when any listed format or explicit build flag matches:

```yaml
Format: Session
Includes:
  - Id: 21d8ebda-d9cc-4c21-9ab3-42e5578ffbb8
    IncludeType: Block
  - Id: 833f8eae-471f-4f6d-9493-eb18dd6d4f5e
    IncludeType: Slide
    ExcludeIf:
      - Format: Keynote
      - Format: ShortSession
      - Flag: OmitDetails
```

Conditions are ORed. Exclusions apply to each include occurrence, so repeated slide or block IDs can have different rules. Blocks remain unchanged when included.

The build format overrides the deck's `Format`; if omitted, the deck format is used, defaulting to `Session` when it is not specified. Pass content-selection flags with repeatable `-Define` arguments. `-SlideDeckUrl` can override the deck URL for that build without changing the saved deck:

```sh
dotnet run --project src/LV/LV.csproj -- Build -SlideDeckId:<deck-guid> -PresentationPath:<output-directory> -Format:Keynote -Define:OmitDetails -SlideDeckUrl:https://example.com/keynote
```

Only `-Format` and `-Define` values participate in exclusion matching.

### Remark.js Output

Build a presentation using Remark.js by selecting `RemarkJs` as the output engine:

```text
LV Build -OutputEngineType:RemarkJs -PresentationPath:<output-directory>
```

The generated `index.html` uses Remark.js and includes the deck's Markdown slides, speaker notes, and image assets.

### Automatic Index Slide

For RevealJS presentations, mark slides that introduce sections to add an index of those sections automatically. When at least one slide is marked, the generated presentation ends with a full-page **Index** slide, after the resources slide if one is generated. Its links use the marked slide titles in presentation order; an empty title falls back to the slide ID. Slides are not marked by default, so decks without section headings do not get an index.

In a YAML repository, set `IsSectionHeading: true` in the section slide's `Slides/<slide-id>.yaml` file, alongside its other fields:

```yaml
Title: Architecture Overview
Layout: FullPage
IsSectionHeading: true
```

In C#, use the slide builder:

```csharp
var slide = new SlideBuilder()
    .Title("Architecture Overview")
    .IsSectionHeading(true)
    .Build();
```

Index generation is enabled by default. To omit it for a particular build, pass `--noindex` to the LV CLI. Supply your own repository path, deck ID, template path, and output directory:

```sh
dotnet run --project src/LV/LV.csproj -- Build -SourceRepoType:YamlFile "-SourceRepoPath:<repository-path>" "-SlideDeckId:<deck-guid>" "-TemplatePath:<revealjs-template-path>" "-PresentationPath:<output-directory>" --noindex
```

Omit `--noindex` to generate the index. You can also set `BuildIndexSlide` to `false` in LV's `defaults.json`, or set `BuilderOptions.BuildIndexSlide` to `false` when using the RevealJS generator directly.

### Fragment Layouts

For RevealJS presentations, fragment layouts reveal a slide's text Content Items one at a time. The first text item is visible when the slide loads; each advance (for example, pressing the right arrow or space bar) reveals the next item. Text items are shown in Content Item order.

| Layout | Description |
| --- | --- |
| `FullPageFragments` | Text items in a full-width table, with no images. |
| `ImageLeftFragments` | Images on the left and text items on the right, like `ImageLeft`. |
| `ImageRightFragments` | Text items on the left and images on the right, like `ImageRight`. |

In a YAML repository, set the slide's `Layout` in its `Slides/<slide-id>.yaml` file:

```yaml
Title: Why It Matters
Layout: ImageRightFragments
```

In C#, pass the layout to the slide builder:

```csharp
var slide = new SlideBuilder()
    .Title("Why It Matters")
    .Layout(Layout.ImageRightFragments)
    .Build();
```

The fragment is applied to the first block of each text item, so keep each item to a single paragraph or list. If an item contains several paragraphs, only its first paragraph is hidden until that item is revealed. Fragment layouts apply only to RevealJS output.

### Presentation Themes

RevealJS presentations select a stylesheet through the deck's `ThemeName` and use a template bundle chosen by `TemplatePath`. See [docs/themes.md](docs/themes.md) for the end-to-end theme workflow, examples of creating a custom theme from CSS or Sass, and separate guidance on other output targets and their current limitations.

### Jupyter Notebook Output

Use the LV CLI with `-OutputEngineType:Jupyter` to export a slide deck as a Jupyter notebook (`.ipynb`) with slideshow metadata for RISE-style presentation workflows.

```sh
dotnet run --project src/LV/LV.csproj -- Build -SourceRepoType:YamlFile "-SourceRepoPath:<repository-path>" "-SlideDeckId:<deck-guid>" "-PresentationPath:<output-directory-or-notebook-file>" -OutputEngineType:Jupyter
```

For Jupyter output:

* If `-PresentationPath` is a directory, LiquidVictor writes `presentation.ipynb` in that directory.
* If `-PresentationPath` ends with `.ipynb`, that exact file path is used.
* Deck `ThemeName` and `Transition` are written into notebook `metadata.livereveal`.
* `--notitle` disables the optional generated title slide.

### LaTeX Math Support

Slide content written in Markdown can include LaTeX mathematical expressions using standard dollar-sign delimiters:

* **Inline math** — wrap an expression in single dollar signs: `$E = mc^2$`
* **Display math** — place double dollar signs on their own lines above and below the expression:
  ```
  $$
  \frac{-b \pm \sqrt{b^2 - 4ac}}{2a}
  $$
  ```

LaTeX is rendered in the browser by [MathJax](https://www.mathjax.org/) through the RevealJS math support. In the default configuration, MathJax is loaded from a CDN rather than bundled locally, so viewing rendered math requires network access unless you reconfigure it. See [docs/latex-support.md](docs/latex-support.md) for a comprehensive guide including more examples and links to LaTeX documentation.

### PowerPoint Import

Existing PowerPoint (`.pptx`) decks can be imported into a LiquidVictor repository as a new Slide Deck using the `LVImport` CLI:

```
LVImport <path-to-pptx> -SourceRepoPath:<path|connection-string> [-SourceRepoType:<YamlFile|Postgres>] [-Slides:1,3,5-7] [-Title:<title>] [--SkipOutput] [--Verbose]
```

* Each PowerPoint slide becomes a Slide. The title placeholder becomes the slide title (or `Slide n` if there is none) and the speaker notes become the slide notes.
* Each text shape becomes a markdown Content Item (content placeholders become bulleted lists) and each embedded picture becomes an image Content Item. Slides with both text and images use the `ImageRight` layout, all others use `FullPage`.
* The deck title, subject and author document properties become the Slide Deck title, subtitle and presenter. The title falls back to the file name.
* Use `-Slides` to import only some of the slides (1-based numbers and ranges). All slides are imported by default.
* Every imported Content Item is tagged with `pptx:<file-name>` (e.g. `pptx:MyTalk.pptx`) so that imported content can be easily found or removed later.
* Tables, charts, SmartArt and linked (non-embedded) pictures are not imported yet; a warning is logged for each one skipped.

## Building the Project

Prototypes and contribution guidelines are forthcoming.

To build the project, take the following steps:

1) Download the code repository and open the LiquidVictor solution file in Visual Studio or equivalent IDE.
1) From a console window at the root of the code repository, execute the git command `git update-index --skip-worktree \src\lv\Properties\launchSettings.json` to tell git not to upload any changes to that file since they are specific to your local installation.
1) Modify the `\src\lv\Properties\launchSettings.json` file to point to the presentation you wish to build (sample presentation repositories are forthcoming).
1) Execute the LV.exe CLI by pressing F5 in Visual Studio or invoking the proper command in your IDE.

## Version Management

**LiquidVictor uses centralized version management** to ensure all projects share the same version number and build settings.

### Current Version
The current version is managed in `src/Directory.Build.props` and is automatically inherited by all projects under the `src/` directory.

### Updating the Version
To update the version for all projects:

1. Edit `src/Directory.Build.props`
2. Update the `<Version>` property:
   ```xml
   <Version>1.10.0</Version>
   ```
3. Optionally update `<AssemblyVersion>` and `<FileVersion>` to match
4. Build the solution to apply the changes

### Verifying the Version
To check the version being used by a specific project:

```powershell
dotnet msbuild path\to\project.csproj -getProperty:Version -nologo
```

For more details, see [docs/VERSION_MANAGEMENT.md](docs/VERSION_MANAGEMENT.md).

For a quick reference of common commands, see [docs/QUICK_REFERENCE.md](docs/QUICK_REFERENCE.md).

## Package Generation

The following projects are configured to generate NuGet packages:

- **LiquidVictor** - Domain layer for media tracking and aggregation
- **LiquidVictor.Data.YamlFile** - YAML file-based data store implementation

### Generating Packages

#### Option 1: Generate All Packages at Once
To generate NuGet packages for all packable projects in a single command:

```powershell
dotnet pack src\LiquidVictor.sln --configuration Release --output .\packages
```

This will create `.nupkg` files in the `packages` directory at the solution root.

#### Option 2: Generate Individual Project Packages
To generate a package for a specific project:

```powershell
# LiquidVictor domain package
dotnet pack src\LiquidVictor\LiquidVictor.csproj --configuration Release --output .\packages

# YamlFile data store package
dotnet pack src\LiquidVictor.Data.YamlFile\LiquidVictor.Data.YamlFile.csproj --configuration Release --output .\packages
```

#### Option 3: Automatic Generation on Build
Both packable projects have `GeneratePackageOnBuild` enabled. Building these projects in **Release** configuration will automatically generate NuGet packages in their respective `bin\Release\` folders.

### Package Output Location
- **Explicit pack command with --output**: Packages are created in the specified directory
- **Automatic pack on build**: Packages are created in `bin\Release\{framework}\` for each target framework

### Publishing Packages
To publish packages to NuGet.org or a private feed:

```powershell
dotnet nuget push .\packages\LiquidVictor.1.9.1.nupkg --source https://api.nuget.org/v3/index.json --api-key YOUR_API_KEY
```

Replace `YOUR_API_KEY` with your actual NuGet API key.
