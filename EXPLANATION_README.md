You are looking at Rider’s **resolved MSBuild import graph**. These files are not part of your application source code. They belong to the installed .NET 10 SDK and are automatically imported because your project begins with:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
```

That one line tells MSBuild to load the ASP.NET Core Web SDK’s configuration and build machinery.

## 1. First, what is MSBuild?

**MSBuild** is the build engine used by .NET.

When you run:

```bash
dotnet build
```

the `dotnet` command starts MSBuild. MSBuild then:

1. Reads your `.csproj`.
2. Loads the referenced SDK.
3. Determines which C# files and NuGet packages belong to the project.
4. Restores dependencies if necessary.
5. Invokes the C# compiler.
6. Copies configuration and content files.
7. Creates the DLL and other output under `bin/`.
8. Reports success, warnings, or errors.

Your `.csproj` is therefore not just project metadata. It is an **MSBuild XML project file**.

---

# 2. What does `Import` mean?

An MSBuild import means:

> Load another MSBuild XML file and treat its contents as though they were part of this project.

For example:

```xml
<Import Project="Sdk.props"
        Sdk="Microsoft.NET.Sdk.Web" />
```

means:

> Locate the `Sdk.props` file belonging to `Microsoft.NET.Sdk.Web` and insert its definitions here.

The SDK-style syntax:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
```

is effectively shorthand for:

```xml
<Project>

  <Import Project="Sdk.props"
          Sdk="Microsoft.NET.Sdk.Web" />

  <!-- Your ECommerceTrainingApi.csproj content is here -->

  <Import Project="Sdk.targets"
          Sdk="Microsoft.NET.Sdk.Web" />

</Project>
```

`Sdk.props` is imported near the beginning, and `Sdk.targets` is imported near the end. ([Microsoft Learn][1])

That import order is the central difference between the two.

---

# 3. The direct difference between `.props` and `.targets`

| File type  | Imported | Primary purpose                                              |
| ---------- | -------: | ------------------------------------------------------------ |
| `.props`   |    Early | Establish defaults, configuration, and initial project items |
| `.targets` |     Late | Define and connect build operations that MSBuild can execute |

A concise mental model is:

```text
.props   = What is this project, and what are its defaults?
.targets = What must MSBuild do to build, run, test, or publish it?
```

However, that is a convention rather than a hard XML restriction. Both files are MSBuild XML files and technically can contain properties, items, and targets. The important distinction is their **position in the import order**. `.props` files are conventionally imported early; `.targets` files are conventionally imported late. ([Microsoft Learn][2])

---

# 4. What a `.props` file usually contains

A `.props` file commonly contains `PropertyGroup`, `ItemGroup`, and `ItemDefinitionGroup` elements.

## 4.1 Properties

A property is usually one named scalar value.

Example:

```xml
<PropertyGroup>
  <TargetFramework>net10.0</TargetFramework>
  <OutputType>Exe</OutputType>
  <Nullable>enable</Nullable>
</PropertyGroup>
```

Conceptually:

```text
TargetFramework = net10.0
OutputType      = Exe
Nullable        = enable
```

MSBuild properties are referenced with this syntax:

```xml
$(TargetFramework)
$(Configuration)
$(OutputPath)
```

Your project might later override an SDK default:

```xml
<PropertyGroup>
  <Nullable>enable</Nullable>
</PropertyGroup>
```

Because `Sdk.props` is imported early, SDK properties commonly act as defaults that your `.csproj` can modify afterward. MSBuild evaluation is order-dependent, and later definitions can replace earlier definitions unless conditions or global-property rules prevent that. ([Microsoft Learn][3])

## 4.2 Items

An item is an entry in a list.

Examples include:

```xml
<ItemGroup>
  <Compile Include="Program.cs" />
  <Content Include="appsettings.json" />
  <PackageReference Include="Swashbuckle.AspNetCore"
                    Version="10.2.3" />
</ItemGroup>
```

Conceptually:

```text
Compile items:
    Program.cs
    Controllers/ProductsController.cs
    Services/ProductService.cs

Content items:
    appsettings.json
    appsettings.Development.json

PackageReference items:
    Swashbuckle.AspNetCore
    Microsoft.EntityFrameworkCore.InMemory
```

The .NET SDK automatically adds many files to these item lists, which is why your `.csproj` does not need to list every `.cs` file manually.

## 4.3 Typical role of `Sdk.props`

`Sdk.props` establishes early information such as:

* This project uses .NET SDK defaults.
* Which default items should be recognized.
* Preliminary output-path rules.
* Language and framework defaults.
* Project-system properties needed by Rider or Visual Studio.
* Publish-related defaults.
* Web-project defaults.

The base .NET SDK’s `Sdk.props` sets early flags such as `UsingNETSdkDefaults`, allowing later imports to know that the SDK-style build conventions are active. ([GitHub][4])

---

# 5. What a `.targets` file usually contains

A `.targets` file normally contains one or more MSBuild `Target` elements.

A **target** is a named unit of build work.

Example:

```xml
<Target Name="CopyTrainingFiles"
        AfterTargets="Build">

  <Copy SourceFiles="TRAINING-LAB.md"
        DestinationFolder="$(OutputPath)" />

</Target>
```

This says:

```text
Target name: CopyTrainingFiles
Run it:      After Build
Action:      Copy TRAINING-LAB.md into the output directory
```

A target contains one or more **tasks**.

In the example:

```xml
<Copy ... />
```

`Copy` is an MSBuild task.

Other tasks can include:

```text
Csc       Compile C# source code
Copy      Copy files
Delete    Delete files
Exec      Run an external command
Message   Write build output
MakeDir   Create a directory
```

MSBuild targets are named, ordered units that group tasks into meaningful build stages. ([Microsoft Learn][5])

## Common targets

A normal .NET project has targets such as:

```text
Restore
ResolveReferences
PrepareForBuild
CoreCompile
Build
Clean
Publish
Pack
```

When you run:

```bash
dotnet build
```

you are essentially asking MSBuild to execute the `Build` target and all targets on which `Build` depends.

When you run:

```bash
dotnet publish
```

you are asking it to execute the `Publish` target and its dependency chain.

The actual .NET build process is assembled from many imported `.targets` files. ([Microsoft Learn][6])

---

# 6. Properties versus targets

These names are easy to confuse.

## Property

A value:

```xml
<TargetFramework>net10.0</TargetFramework>
```

It answers:

```text
What framework does this project target?
```

## Target

An executable build stage:

```xml
<Target Name="Build">
    ...
</Target>
```

It answers:

```text
What steps must MSBuild execute to build the project?
```

## Task

One operation inside a target:

```xml
<Copy SourceFiles="..." DestinationFolder="..." />
```

It answers:

```text
What specific operation should happen?
```

The hierarchy is:

```text
Project
├── Properties
├── Items
└── Targets
    └── Tasks
```

---

# 7. Evaluation phase versus execution phase

MSBuild has two important conceptual phases.

## Phase 1: Evaluation

MSBuild reads:

* `.props` files
* your `.csproj`
* imported project files
* `.targets` files

It evaluates:

* properties
* items
* conditions
* imports
* available target definitions

At this stage, MSBuild is building an internal model of the project.

Conceptually:

```text
TargetFramework = net10.0
Configuration   = Debug
Compile files   = Program.cs, Controllers/*.cs, ...
Packages        = EF Core, Swagger, ...
Targets         = Build, Clean, Publish, ...
```

Imported files are evaluated when MSBuild encounters them. Target bodies are defined during evaluation but are not executed yet. ([Microsoft Learn][7])

## Phase 2: Execution

MSBuild decides which target was requested and then runs its dependency graph.

For:

```bash
dotnet build
```

it executes something conceptually like:

```text
PrepareForBuild
    ↓
ResolveReferences
    ↓
GenerateFiles
    ↓
CoreCompile
    ↓
CopyFilesToOutputDirectory
    ↓
Build
```

The exact graph is much larger, but that is the general model.

---

# 8. Why `.props` comes before your `.csproj`

Suppose the SDK provides this default:

```xml
<PropertyGroup>
  <Nullable>disable</Nullable>
</PropertyGroup>
```

Then your project contains:

```xml
<PropertyGroup>
  <Nullable>enable</Nullable>
</PropertyGroup>
```

The effective order is:

```text
1. Sdk.props says Nullable = disable
2. Your .csproj says Nullable = enable
3. Final value is enable
```

This is why early imports are useful for defaults.

SDK files often use conditions to avoid overriding values already supplied elsewhere:

```xml
<PropertyGroup>
  <SomeSetting Condition="'$(SomeSetting)' == ''">
    DefaultValue
  </SomeSetting>
</PropertyGroup>
```

That means:

```text
Only apply DefaultValue when the project has not already supplied a value.
```

---

# 9. Why `.targets` comes after your `.csproj`

A build target often needs to know the final project settings.

For example:

```xml
<Target Name="CompileProject">
  <!-- Uses $(TargetFramework), @(Compile), references, output paths, etc. -->
</Target>
```

Before that target is defined and executed, MSBuild should already know:

```text
TargetFramework
Configuration
RuntimeIdentifier
Compile files
Package references
Output directory
Publish settings
```

Importing `.targets` late lets the SDK:

* see the project’s final configuration;
* define build steps around that configuration;
* add behavior before or after standard targets;
* use properties and items established by the project and earlier imports.

That is why custom build behavior is generally placed in a `.targets` file rather than an early `.props` file.

---

# 10. What Rider’s `Imports` node represents

The `Imports` section in Rider is a **virtual diagnostic view**.

It is not this physical directory:

```text
ECommerceTrainingApi/Imports
```

No such application folder exists.

Rider is showing all MSBuild files that were automatically loaded for your project.

Those files normally reside somewhere under your installed .NET SDK, conceptually:

```text
<dotnet-sdk-location>/
└── sdk/
    └── 10.0.301/
        └── Sdks/
            ├── Microsoft.NET.Sdk/
            ├── Microsoft.NET.Sdk.Web/
            ├── Microsoft.NET.Sdk.Razor/
            ├── Microsoft.NET.Sdk.Web.ProjectSystem/
            └── Microsoft.NET.Sdk.Publish/
```

The exact root depends on how .NET was installed on your Mac. You can find it with:

```bash
dotnet --info
```

Look for:

```text
Base Path:
```

These files are provided by the SDK. You should not edit them directly because:

* they affect many projects;
* SDK updates can replace them;
* changing them can break normal builds;
* project-specific customization belongs in the `.csproj`, `Directory.Build.props`, or `Directory.Build.targets`.

---

# 11. Why Rider shows nested `Sdk.props`

Your screenshot shows approximately:

```text
Imports
└── Sdk.props
    └── Sdk.Server.props
        ├── Sdk.props in Microsoft.NET.Sdk
        ├── Sdk.props in Microsoft.NET.Sdk.Razor
        ├── Sdk.props in Microsoft.NET.Sdk.Web.ProjectSystem
        └── Sdk.props in Microsoft.NET.Sdk.Publish
```

This is a chain of nested imports.

It means:

```text
Your project imports Microsoft.NET.Sdk.Web/Sdk.props
        ↓
That file imports Sdk.Server.props
        ↓
Sdk.Server.props imports several supporting SDKs
```

Each layer contributes part of the final project behavior.

---

# 12. `Sdk.props` at the top

This is the entry-point properties file for:

```text
Microsoft.NET.Sdk.Web
```

It is loaded because your `.csproj` says:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
```

Its role is to determine which web-project branch applies.

A Web SDK can support different web application categories. For your ASP.NET Core REST API, the relevant branch is the server-hosted branch.

That leads to:

```text
Sdk.Server.props
```

---

# 13. `Sdk.Server.props`

This is the early-configuration file for server-side ASP.NET Core applications.

Your REST API is server-side because:

* Kestrel hosts an HTTP server;
* controllers receive HTTP requests;
* the application executes on the server;
* it is not a browser-hosted WebAssembly application.

`Sdk.Server.props` assembles the early definitions needed by a server web project. The current Web SDK source contains separate server-oriented props and targets files. ([GitHub][8])

It then imports other SDK layers.

---

# 14. `Sdk.props in Microsoft.NET.Sdk`

This is the base .NET SDK layer.

It supplies capabilities common to ordinary .NET projects, not just web projects.

It is responsible for foundational behavior such as:

* C# project defaults;
* target framework handling;
* default compile items;
* assembly output;
* references;
* NuGet package integration;
* standard `bin` and `obj` conventions;
* compiler configuration.

Conceptually:

```text
Microsoft.NET.Sdk.Web
        uses
Microsoft.NET.Sdk
```

The Web SDK does not replace the normal .NET SDK. It extends it.

Your API still needs the ordinary .NET SDK to compile:

```text
Program.cs
Controllers/*.cs
Services/*.cs
Domain/*.cs
```

---

# 15. `Sdk.props in Microsoft.NET.Sdk.Razor`

This imports early support for ASP.NET Core Razor capabilities.

Razor is used by technologies such as:

* Razor Pages
* MVC `.cshtml` views
* Razor class libraries
* Blazor components

Your current REST API may not contain any Razor files. Nevertheless, the server-side Web SDK composes multiple web capabilities so it can support projects that add Razor content later.

An imported SDK does not imply that every feature is actively doing work. Many targets and items are conditional.

For example:

```text
No .cshtml files
    ↓
Razor compilation stages may have nothing to process
```

---

# 16. `Sdk.props in Microsoft.NET.Sdk.Web.ProjectSystem`

This provides metadata and defaults used by IDE project systems such as Rider and Visual Studio.

The **project system** is the IDE machinery that understands:

* which files belong to the project;
* how files are categorized;
* which run configurations are available;
* how launch settings are interpreted;
* how project properties are displayed;
* how design-time builds work;
* how web-specific project capabilities are identified.

A **design-time build** is a lightweight MSBuild evaluation performed by the IDE to understand the project while you edit it. It is used for features such as:

* code completion;
* error highlighting;
* navigation;
* dependency display;
* framework recognition.

It is not necessarily producing the final DLL every time.

---

# 17. `Sdk.props in Microsoft.NET.Sdk.Publish`

This contributes early defaults used by:

```bash
dotnet publish
```

Publishing is different from normal compilation.

## Build output

```bash
dotnet build
```

creates development build artifacts such as:

```text
bin/Debug/net10.0/ECommerceTrainingApi.dll
```

## Publish output

```bash
dotnet publish
```

creates a deployment-ready directory containing the files required to run the application in an environment such as Azure App Service.

Publish configuration may determine:

* publish directory;
* runtime-specific behavior;
* which content files are copied;
* whether the deployment is framework-dependent or self-contained;
* web-specific publishing steps;
* configuration transformations.

Your Azure deployment script uses publishing before deploying the output.

---

# 18. The `.targets` side of your screenshot

The lower half shows approximately:

```text
Sdk.targets
└── Sdk.Server.targets
    ├── Microsoft.NET.Sdk.Web.BeforeCommon.targets
    ├── Sdk.targets in Microsoft.NET.Sdk
    ├── Sdk.targets in Microsoft.NET.Sdk.Razor
    ├── Sdk.targets in Microsoft.NET.Sdk.Web.ProjectSystem
    └── Sdk.targets in Microsoft.NET.Sdk.Publish
```

This is the executable build-behavior side of the same SDK composition.

---

# 19. `Sdk.targets` at the top

This is the Web SDK’s late import entry point.

It does not mean that `Sdk.targets` is one executable target.

It is a **file** named `Sdk.targets`.

Inside that file, it can:

* import other `.targets` files;
* define properties or items needed late;
* define named targets;
* attach targets before or after other targets;
* configure web-specific build behavior.

This distinction matters:

```text
Sdk.targets     = a file
<Target ...>    = an executable MSBuild target defined inside a file
```

---

# 20. `Sdk.Server.targets`

This is the server-side Web SDK’s late build integration.

It connects the build process for ASP.NET Core server applications.

It helps assemble behavior required for:

* compiling the server project;
* processing web content;
* supporting static web assets when present;
* coordinating Razor when present;
* generating hosting and publish output;
* integrating with common .NET build targets.

The `.props` counterpart established early settings; the `.targets` counterpart adds or connects executable build stages.

```text
Sdk.Server.props   → early server project configuration
Sdk.Server.targets → late server build behavior
```

---

# 21. `Microsoft.NET.Sdk.Web.BeforeCommon.targets`

The name can be read literally:

```text
Microsoft.NET.Sdk.Web
Before
Common targets
```

This file supplies web-specific configuration that must be available before the normal shared .NET build targets are imported or executed.

The standard build machinery is shared by many project types. The Web SDK sometimes needs to adjust that machinery before the common build targets are loaded.

This file is therefore a bridge between:

```text
ASP.NET Core web-specific build behavior
```

and:

```text
normal .NET compilation behavior
```

The .NET SDK repository identifies this as part of the Web Project System target layer. ([GitHub][8])

---

# 22. `Sdk.targets in Microsoft.NET.Sdk`

This provides the main standard .NET build pipeline.

It includes or imports behavior for activities such as:

* resolving framework references;
* resolving NuGet references;
* discovering source files;
* generating assembly metadata;
* invoking the C# compiler;
* copying output files;
* producing `.deps.json`;
* producing `.runtimeconfig.json`;
* cleaning;
* packing;
* publishing integration.

This is the layer that ultimately helps turn:

```text
Program.cs
Controllers
Services
Domain
```

into:

```text
ECommerceTrainingApi.dll
ECommerceTrainingApi.deps.json
ECommerceTrainingApi.runtimeconfig.json
```

The official .NET SDK repository contains the main `Microsoft.NET.Sdk.targets` file that assembles these build capabilities. ([GitHub][9])

---

# 23. `Sdk.targets in Microsoft.NET.Sdk.Razor`

This provides actual Razor-related build stages when Razor content exists.

For example, it can participate in:

* discovering Razor files;
* generating C# from Razor;
* compiling generated code;
* processing Razor component metadata;
* creating Razor-related output.

For this REST API, those targets may be imported but have little or no work because the application currently has no Razor pages or components.

---

# 24. `Sdk.targets in Microsoft.NET.Sdk.Web.ProjectSystem`

This supplies web-project behavior used by the IDE and design-time build.

It can help Rider understand:

* that the project is an ASP.NET Core web project;
* how launch profiles should be presented;
* how project items should be categorized;
* what web-specific capabilities are available;
* what information is needed for tooling.

Some of this behavior is primarily for IDE understanding rather than final application runtime behavior.

---

# 25. `Sdk.targets in Microsoft.NET.Sdk.Publish`

This provides executable publishing stages.

When you run:

```bash
dotnet publish
```

these targets help:

* compute which files are publishable;
* collect assemblies;
* collect configuration files;
* collect static assets;
* create the publish directory;
* copy files to the publish directory;
* run web-specific publish logic.

The SDK source organizes publish behavior into compute, copy, transformation, and provider-specific target sets. ([GitHub][8])

---

# 26. The entire import order for your project

Conceptually, MSBuild reads your project in this order:

```text
1. Microsoft.NET.Sdk.Web/Sdk.props
      │
      └── Sdk.Server.props
            ├── base .NET props
            ├── Razor props
            ├── Web Project System props
            └── Publish props

2. Your ECommerceTrainingApi.csproj
      ├── TargetFramework = net10.0
      ├── Nullable = enable
      ├── PackageReference definitions
      └── other project settings

3. Microsoft.NET.Sdk.Web/Sdk.targets
      │
      └── Sdk.Server.targets
            ├── Web BeforeCommon targets
            ├── base .NET targets
            ├── Razor targets
            ├── Web Project System targets
            └── Publish targets
```

Then MSBuild executes the target requested by the command.

For example:

```bash
dotnet build
```

results conceptually in:

```text
Evaluate all imports and project settings
                ↓
Locate Build target
                ↓
Resolve target dependencies
                ↓
Run compiler and supporting tasks
                ↓
Write output to bin/Debug/net10.0
```

---

# 27. Concrete analogy

Think of building a house.

## `.props`

The early specification:

```text
House type:       Two-story
Foundation type:  Concrete
Material:         Brick
Number of rooms:  4
```

These values establish what will be built.

## Your `.csproj`

Your project-specific decisions:

```text
Change number of rooms to 5
Add a garage
Use energy-efficient windows
```

## `.targets`

The ordered construction plan:

```text
Prepare site
Pour foundation
Build frame
Install electrical wiring
Install plumbing
Complete roof
Inspect building
```

## Tasks

Individual operations inside those stages:

```text
Mix concrete
Cut lumber
Copy blueprint
Install a window
```

In exact MSBuild terminology:

```text
.props     → early definitions and defaults
.csproj    → your project-specific configuration
.targets   → build stages and their integration
tasks      → individual operations inside targets
```

---

# 28. What you should and should not modify

You normally modify:

```text
ECommerceTrainingApi.csproj
Directory.Build.props
Directory.Build.targets
```

You do not normally modify:

```text
Microsoft.NET.Sdk.Web/Sdk.props
Microsoft.NET.Sdk.Web/Sdk.targets
Microsoft.NET.Sdk/Sdk.props
Microsoft.NET.Sdk/Sdk.targets
```

Those belong to the installed SDK.

## Use `.csproj` for project-specific settings

Example:

```xml
<PropertyGroup>
  <TargetFramework>net10.0</TargetFramework>
  <Nullable>enable</Nullable>
  <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
</PropertyGroup>
```

## Use `Directory.Build.props` for shared defaults

Example:

```xml
<Project>
  <PropertyGroup>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

This can affect all projects beneath that directory.

## Use `Directory.Build.targets` for shared build behavior

Example:

```xml
<Project>
  <Target Name="ShowBuildInformation"
          BeforeTargets="Build">
    <Message Importance="high"
             Text="Building $(MSBuildProjectName) for $(TargetFramework)" />
  </Target>
</Project>
```

Because `Directory.Build.props` is imported early, it is suited to defaults. Because `Directory.Build.targets` is imported later, it is suited to build extensions that need access to project and package values. ([Microsoft Learn][10])

## Final distinction

```text
Sdk.props
    Early SDK configuration.
    Defines defaults and initial project information.
    Loaded before most of your project configuration.

Sdk.targets
    Late SDK build implementation.
    Defines and connects Build, Clean, Publish, and related operations.
    Loaded after your project configuration.

Imports node
    Rider's view of the MSBuild files automatically pulled into your project.

Sdk.Server.*
    The ASP.NET Core server-side branch of Microsoft.NET.Sdk.Web.

Microsoft.NET.Sdk.*
    The base .NET compilation and output machinery.

Microsoft.NET.Sdk.Razor.*
    Razor-related support, active when Razor content is present.

Microsoft.NET.Sdk.Web.ProjectSystem.*
    IDE and design-time support for web projects.

Microsoft.NET.Sdk.Publish.*
    Deployment-ready publishing behavior.
```

[1]: https://learn.microsoft.com/en-us/visualstudio/msbuild/how-to-use-project-sdk?view=visualstudio&utm_source=chatgpt.com "Reference an MSBuild Project SDK"
[2]: https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-your-build?view=visualstudio&utm_source=chatgpt.com "Customize your build with extensibility hooks - MSBuild"
[3]: https://learn.microsoft.com/en-us/visualstudio/msbuild/msbuild-properties?view=visualstudio&utm_source=chatgpt.com "Explore MSBuild name-value properties"
[4]: https://github.com/dotnet/sdk/blob/master/src/Tasks/Microsoft.NET.Build.Tasks/sdk/Sdk.props?utm_source=chatgpt.com "Sdk.props - Microsoft.NET.Build.Tasks"
[5]: https://learn.microsoft.com/en-us/visualstudio/msbuild/msbuild-targets?view=visualstudio&utm_source=chatgpt.com "Use MSBuild targets to create small build units"
[6]: https://learn.microsoft.com/en-us/visualstudio/msbuild/how-to-extend-the-visual-studio-build-process?view=visualstudio&utm_source=chatgpt.com "Extend and customize the build process - MSBuild"
[7]: https://learn.microsoft.com/en-us/visualstudio/msbuild/msbuild-glossary?view=visualstudio&utm_source=chatgpt.com "MSBuild glossary"
[8]: https://github.com/dotnet/sdk/blob/main/sdk.slnx?utm_source=chatgpt.com "sdk/sdk.slnx at main · dotnet/sdk"
[9]: https://github.com/dotnet/sdk/blob/main/src/Tasks/Microsoft.NET.Build.Tasks/targets/Microsoft.NET.Sdk.targets?utm_source=chatgpt.com "Microsoft.NET.Sdk.targets - Tasks"
[10]: https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-by-directory?view=visualstudio&utm_source=chatgpt.com "Customize the build by folder - MSBuild"
