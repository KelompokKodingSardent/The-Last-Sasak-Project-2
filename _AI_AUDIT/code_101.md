# code — Part 101


## `Unity.PlasticSCM.Editor.csproj` (segment 1/2)

```text
<Project ToolsVersion="Current">
  <!-- Generated file, do not modify, your changes will be overwritten (use AssetPostprocessor.OnGeneratedCSProject) -->
  <PropertyGroup>
    <BaseIntermediateOutputPath>Temp\obj\$(Configuration)\$(MSBuildProjectName)</BaseIntermediateOutputPath>
    <IntermediateOutputPath>$(BaseIntermediateOutputPath)</IntermediateOutputPath>
  </PropertyGroup>
  <Import Project="Sdk.props" Sdk="Microsoft.NET.Sdk" />
  <ItemGroup>
    <ProjectCapability Include="Unity" />
  </ItemGroup>
  <PropertyGroup>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <EnableDefaultItems>false</EnableDefaultItems>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <LangVersion>9.0</LangVersion>
    <Configurations>Debug;Release</Configurations>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <RootNamespace></RootNamespace>
    <OutputType>Library</OutputType>
    <AppDesignerFolder>Properties</AppDesignerFolder>
    <AssemblyName>Unity.PlasticSCM.Editor</AssemblyName>
    <TargetFramework>netstandard2.1</TargetFramework>
    <BaseDirectory>.</BaseDirectory>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Debug|AnyCPU' ">
    <DebugSymbols>true</DebugSymbols>
    <DebugType>full</DebugType>
    <Optimize>false</Optimize>
    <OutputPath>Temp\bin\Debug\</OutputPath>
    <DefineConstants>UNITY_6000_3_23;UNITY_6000_3;UNITY_6000;UNITY_5_3_OR_NEWER;UNITY_5_4_OR_NEWER;UNITY_5_5_OR_NEWER;UNITY_5_6_OR_NEWER;UNITY_2017_1_OR_NEWER;UNITY_2017_2_OR_NEWER;UNITY_2017_3_OR_NEWER;UNITY_2017_4_OR_NEWER;UNITY_2018_1_OR_NEWER;UNITY_2018_2_OR_NEWER;UNITY_2018_3_OR_NEWER;UNITY_2018_4_OR_NEWER;UNITY_2019_1_OR_NEWER;UNITY_2019_2_OR_NEWER;UNITY_2019_3_OR_NEWER;UNITY_2019_4_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2020_2_OR_NEWER;UNITY_2020_3_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2021_2_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2022_2_OR_NEWER;UNITY_2022_3_OR_NEWER;UNITY_2023_1_OR_NEWER;UNITY_2023_2_OR_NEWER;UNITY_2023_3_OR_NEWER;UNITY_6000_0_OR_NEWER;UNITY_6000_1_OR_NEWER;UNITY_6000_2_OR_NEWER;UNITY_6000_3_OR_NEWER;PLATFORM_ARCH_64;UNITY_64;UNITY_INCLUDE_TESTS;ENABLE_AR;ENABLE_AUDIO;ENABLE_AUDIO_SCRIPTABLE_PIPELINE;ENABLE_CACHING;ENABLE_CLOTH;ENABLE_EVENT_QUEUE;ENABLE_MICROPHONE;ENABLE_MULTIPLE_DISPLAYS;ENABLE_PHYSICS;ENABLE_TEXTURE_STREAMING;ENABLE_VIRTUALTEXTURING;ENABLE_LZMA;ENABLE_UNITYEVENTS;ENABLE_VR;ENABLE_WEBCAM;ENABLE_UNITYWEBREQUEST;ENABLE_WWW;ENABLE_CLOUD_SERVICES;ENABLE_CLOUD_SERVICES_ADS;ENABLE_CLOUD_SERVICES_USE_WEBREQUEST;ENABLE_UNITY_CONSENT;ENABLE_UNITY_CLOUD_IDENTIFIERS;ENABLE_CLOUD_SERVICES_CRASH_REPORTING;ENABLE_CLOUD_SERVICES_NATIVE_CRASH_REPORTING;ENABLE_CLOUD_SERVICES_PURCHASING;ENABLE_CLOUD_SERVICES_ANALYTICS;ENABLE_CLOUD_SERVICES_BUILD;ENABLE_EDITOR_GAME_SERVICES;ENABLE_UNITY_GAME_SERVICES_ANALYTICS_SUPPORT;ENABLE_CLOUD_LICENSE;ENABLE_EDITOR_HUB_LICENSE;ENABLE_WEBSOCKET_CLIENT;ENABLE_GENERATE_NATIVE_PLUGINS_FOR_ASSEMBLIES_API;ENABLE_DIRECTOR_AUDIO;ENABLE_DIRECTOR_TEXTURE;ENABLE_MANAGED_JOBS;ENABLE_MANAGED_TRANSFORM_JOBS;ENABLE_MANAGED_ANIMATION_JOBS;ENABLE_MANAGED_AUDIO_JOBS;ENABLE_MANAGED_UNITYTLS;INCLUDE_DYNAMIC_GI;ENABLE_SCRIPTING_GC_WBARRIERS;PLATFORM_SUPPORTS_MONO;RENDER_SOFTWARE_CURSOR;ENABLE_MARSHALLING_TESTS;ENABLE_VIDEO;ENABLE_NAVIGATION_OFFMESHLINK_TO_NAVMESHLINK;ENABLE_ACCELERATOR_CLIENT_DEBUGGING;ENABLE_ACCESSIBILITY_SCREEN_READER;TEXTCORE_1_0_OR_NEWER;EDITOR_ONLY_NAVMESH_BUILDER_DEPRECATED;PLATFORM_STANDALONE_WIN;PLATFORM_STANDALONE;UNITY_STANDALONE_WIN;UNITY_STANDALONE;ENABLE_RUNTIME_GI;ENABLE_MOVIES;ENABLE_NETWORK;ENABLE_NVIDIA;ENABLE_AMD;ENABLE_CRUNCH_TEXTURE_COMPRESSION;ENABLE_CLOUD_SERVICES_ENGINE_DIAGNOSTICS;ENABLE_OUT_OF_PROCESS_CRASH_HANDLER;ENABLE_CLUSTER_SYNC;ENABLE_CLUSTERINPUT;PLATFORM_UPDATES_TIME_OUTSIDE_OF_PLAYER_LOOP;GFXDEVICE_WAITFOREVENT_MESSAGEPUMP;PLATFORM_USES_EXPLICIT_MEMORY_MANAGER_INITIALIZER;PLATFORM_SUPPORTS_WAIT_FOR_PRESENTATION;PLATFORM_SUPPORTS_SPLIT_GRAPHICS_JOBS;PLATFORM_USES_VULKAN_OLD_SWAPCHAIN;ENABLE_MONO;NET_4_6;NET_UNITY_4_8;ENABLE_PROFILER;ENABLE_PROFILER_ASSISTANT_INTEGRATION;DEBUG;TRACE;UNITY_ASSERTIONS;UNITY_EDITOR;UNITY_EDITOR_64;UNITY_EDITOR_WIN;ENABLE_UNITY_COLLECTIONS_CHECKS;ENABLE_BURST_AOT;UNITY_TEAM_LICENSE;ENABLE_CUSTOM_RENDER_TEXTURE;ENABLE_DIRECTOR;ENABLE_LOCALIZATION;ENABLE_SPRITES;ENABLE_TERRAIN;ENABLE_TILEMAP;ENABLE_TIMELINE;ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER;TEXTCORE_FONT_ENGINE_1_5_OR_NEWER;TEXTCORE_TEXT_ENGINE_1_5_OR_NEWER;TEXTCORE_FONT_ENGINE_1_6_OR_NEWER;UNITY_PIPELINE_URP;UNITY_MCP_READY;UNITY_MCP_DEPS_60;CSHARP_7_OR_LATER;CSHARP_7_3_OR_NEWER;UNITY_EDITOR_ONLY_COMPILATION</DefineConstants>
    <ErrorReport>prompt</ErrorReport>
    <WarningLevel>4</WarningLevel>
    <NoWarn>0169;USG0001</NoWarn>
    <AllowUnsafeBlocks>True</AllowUnsafeBlocks>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Release|AnyCPU' ">
    <DebugType>pdbonly</DebugType>
    <Optimize>true</Optimize>
    <OutputPath>Temp\bin\Release\</OutputPath>
    <ErrorReport>prompt</ErrorReport>
    <WarningLevel>4</WarningLevel>
    <NoWarn>0169;USG0001</NoWarn>
    <AllowUnsafeBlocks>True</AllowUnsafeBlocks>
  </PropertyGroup>
  <PropertyGroup>
    <NoStandardLibraries>true</NoStandardLibraries>
    <NoStdLib>true</NoStdLib>
    <NoConfig>true</NoConfig>
    <DisableImplicitFrameworkReferences>true</DisableImplicitFrameworkReferences>
    <MSBuildWarningsAsMessages>MSB3277</MSBuildWarningsAsMessages>
  </PropertyGroup>
  <PropertyGroup>
    <UnityProjectGenerator>Package</UnityProjectGenerator>
    <UnityProjectGeneratorVersion>2.0.29</UnityProjectGeneratorVersion>
    <UnityProjectGeneratorStyle>SDK</UnityProjectGeneratorStyle>
    <UnityProjectType>Editor:5</UnityProjectType>
    <UnityBuildTarget>StandaloneWindows64:19</UnityBuildTarget>
    <UnityVersion>6000.3.23f1</UnityVersion>
  </PropertyGroup>
  <ItemGroup>
    <Analyzer Include="C:\Users\asus ZenBook\.vscode\extensions\visualstudiotoolsforunity.vstuc-1.3.2\Analyzers\Microsoft.Unity.Analyzers.dll" />
    <Analyzer Include="C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Tools\BuildPipeline\Unity.SourceGenerators\Unity.SourceGenerators.dll" />
    <Analyzer Include="C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Tools\BuildPipeline\Unity.SourceGenerators\Unity.Properties.SourceGenerator.dll" />
    <Analyzer Include="C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Tools\BuildPipeline\Unity.SourceGenerators\Unity.UIToolkit.SourceGenerator.dll" />
  </ItemGroup>
  <ItemGroup>
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\UpdateProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\SingleCharacterElementGenerator.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Errors\ErrorsListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DropDownTextField.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\UnityBigFileChecker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\ChangesetNumberShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextEditorComponent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\DiffTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextViewPosition.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\NameMatchedDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Search\RegexSearchStrategy.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesViewPendingChangeMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\CanvasScrollView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\MetaPath.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\IncomingChangesSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\DocumentLine.LineNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\PropertyRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\ImageViewer\ImageContentView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLinesInvalidException.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\Property\PropertyDiffNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\LabelsSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CloudEdition\Welcome\SignInWithEmailPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextMate\TextMateColoringTransformer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\SplitterState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\SummaryTextArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessWorkspaceStatusChangeListener.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CheckWorkspaceTreeNodeStatus.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\VirtualShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\PlasticApp.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessHistoryViewLauncher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DiffHeaderRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\ITextAnchor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\ImageViewPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Properties\PropertiesPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Topbar\NotificationsArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\TextArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\PerformInitialCheckin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\ParentWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\Tree\CloudWorkspacesTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\EditorWindowInternal.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DelayedActionByFramesRunner.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Settings\OpenUVCSProjectSettings.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Toolbar\ZoomOptionsView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\Swipe\SwipeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\IZoomableImageView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EnumPopupSetting.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\ClientConfiguration.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\LabelsViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Filters\Date\DateFilterButtonPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\Dialogs\CheckinDialogOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\TextLayer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Colors\BrExColors.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\ColumnHeaderShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\DirectoryContentPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\WebApi\IsCollabProjectMigratedResponse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\ProgressOperationHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextAnchorTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorCollapsedLinesProvider.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Game\Launcher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BrowseRepository\BrowseRepositoryTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\HeaderRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\MergeSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\MovedEvilTwinMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Properties\PropertiesRefreshNotifier.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\GenericProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DockEditorWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\ShelvedChangesNotification.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\Processor\UVCSAssetsProcessor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\VirtualCanvas.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\NavigationPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\Cache\BuildPathDictionary.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\BranchListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hashing\XxHashShared.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\UncontrolledPopupWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\NewNameDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\Processor\UVCSAssetPostprocessor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorSaveKeyBinding.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\ImageDiffViewer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\SyntaxHighlightMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\StatusBar\WindowStatusBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\WebApi\ChangesetFromCollabCommitResponse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\ImmutableStack.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\ObjectIconResolver.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\HistoryListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\Dialogs\CheckinDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesTreeHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Errors\ErrorsPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\IncomingChangesTreeHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Connections\ParentLinkConnectionPoints.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BrowseRepository\BrowseRepositoryPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Text\TextRun.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\ICodeEditorSettingsChangeListener.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DiffControlOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\EditorDiffContent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\ProjectViewAssetSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityConstants.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLineText.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\ShareWorkspace\ShareWorkspacePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\DragDropException.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Colors\ColorProvider.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DiffCalculator.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Images.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\DrawOperationSuccess.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\LineManager.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\ProgressOperationHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\SaveChangeInfo.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\OrganizationsInformation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\HistorySelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\ProjectPath.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\TextView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\EditingCommands.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\TextureLoader.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\DrawCommentTextArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CloudEdition\Welcome\AutoLogin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\ComponentReorderDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DelayedActionBySecondsRunner.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DataLossKind.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\IVisualLineTransformer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\IImageDiffToolbar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\Dialogs\DeleteBranchDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetsTab_Operations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\BrExShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Settings\UVCSProjectSettingsProvider.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetsListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\GetSelectedPaths.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Shelves\ShelvesTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\GenericMenuExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\RopeTextReader.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\LoadAsset.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\SwitchModeConfirmationDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Avatar\ApplyCircleMask.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\ITextViewConnect.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\DrawTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityPlasticGuiMessage.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\SideBySide\SideBySideView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\StatusBar\NotificationBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\CheckoutChangesetViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetsSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\LabelsListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Shelves\ShelvesListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Inspector\Properties\Changeset\ChangesetPropertiesPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\TreeViewItemExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\ImageDiffExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\LaunchInstaller.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EditorDispatcher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawActionHelpBox.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\VCSBuiltInPlugin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\Meta\MetaFileDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Zoom\BrExZoom.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\GetOverlayRect.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\RopeTextSource.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\IImmutableStack.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\ColorFromText.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\IdentityPairedDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\UpdateProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\ProjectPackages.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\DocumentLine.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\HostView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorScrollEvents.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\HierarchyViewAssetMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DialogWithCheckBox_Legacy.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\ShareWorkspace\ShareWorkspaceDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\UpdateReport\UpdateReportDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DragAndDrop\AskUserForExistingFile.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSNotification.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\RectangleSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EditorWindowHost.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\PackageEntryPoint.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AppDomainHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Options\ConditionalFormat\FormatRuleMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\SettingsWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Connections\BezierCurveExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\AssetType.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\ShelvedChangesNotification.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\FilesFilterPatternsMenuBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\ImageContentControl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\DocumentLineTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\EllipticalArc.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\Filtering\ObjectDiffOptions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\BranchesSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\KeyboardActions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\ProgressControlsForDialogs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\UnityDiffWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Dialogs\DependenciesDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\DrawItemsGridView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\ContainerWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\LabelsTab_Operations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLine.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\History\MoveRealizationInfoDetailsPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\MergeTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\RefreshAssetsPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\DivergentMoveMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Indentation\DefaultIndentationStrategy.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\Dialogs\RepositoriesListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawStaticElement.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\Dialogs\CreateLabelViewUIToolkit.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\ControlBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\OnionSkin\OnionSkinView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ChangeFont.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\ItemsPosition.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\PlasticTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\SyntaxHighlight\UnitySyntaxLanguages.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\WeakLineTracker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\RunModal.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Locks\LocksViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\PlasticDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Connections\ShapeConnectionBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Colors\BrExLineDashPatterns.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\Property\PropertyDiff.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Menu\BranchExplorerViewLabelMenuOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Inspector\Properties\SelectedRepObjectInfoData.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\LaunchDiffOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\UnityDiffTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WebApi\CurrentUserAdminCheckResponse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Connections\Degrees.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Keyboard.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\Deque.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\VirtualShapeFactory.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\ChangelistTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\SwitchUVCSPlugin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Attributes\AttributeDataDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\ColumnRulerRenderer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\DrawProgressForOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\CloseWindowIfOpened.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawSearchField.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\ProjectViewUVCSAssetMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\Cache\RemoteStatusCache.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\IsResolved.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Indentation\CSharp\IndentationReformatter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\GuiEnabled.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\OffsetChangeMap.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLineLinkText.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextDocument.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\Property\PropertyDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WebApi\WebRestApiClient.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\AnimationClipCurveLabels.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\RectExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Dialogs\CheckinConflictsDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Colors\BrExLineWidths.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\Unsupported.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSConnectionMonitor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\EmptySelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\RecommendToEnableManualCheckout.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\HistoryTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\EncodingDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\Dialogs\RenameBranchDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\CursorExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\LeafPropertyData.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Platform\PathFigure.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\HistoryListViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\GroupHeaderRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\ProjectLoadedCounter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessWorkspaceWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\MergeTreeHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\HierarchyExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Errors\ErrorsDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\AssetFilesFilterPatternsMenuBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Connections\MergeLinkGeometry.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextMate\GenericLineTransformer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\BranchesList\ErrorEmptyState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\DataLossDetection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\Dialogs\RenameLabelDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\DrawAssetOverlayIcon.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\BranchExplorerFocusListener.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\Constants.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\OverlayProgressControls.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Shelves\ShelvesListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Dialogs\LaunchCheckinConflictsDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\TryClipSegment.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\IncomingChangesNotification.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\GroupHeaderLabels.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Avatar\GetAvatar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UnityConfigurationChecker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\BringWindowToFront.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\TextViewWeakEventManager.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\HeightTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\OverlayProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ChangeFontDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\MoveAddMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ActionBarsHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EditorVersion.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbarButtonIsShownPreference.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\UnityMergeTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLineElement.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\StackTraceChecker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\CheckinProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\BranchesList\LoadingEmptyState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\CharRope.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\AuthToken.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DiffControl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\IDocument.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\BranchExplorerView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\DrawExpandedTreeNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\ChangeTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\SSOCredentialsDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\Processor\UVCSAssetModificationProcessor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLineConstructionStartEventArgs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Errors\ErrorListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\EncryptionConfigurationDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\EnumExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\ObjectContent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UnityObjectInstance.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\ToolbarMouseBoundary.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\SplitterSettings.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\CaretNavigationCommandHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetsListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\BigFileMessagePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\DiffSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\UpdateReport\ErrorListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\Dialogs\RepositoryExplorerDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Attributes\CreateAttributeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\ChangeTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\AutoConfig.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\CaretWeakEventHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\EditedTextBlockMarker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DiffBarActions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\CreatedChangesetEmptyStatePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\CycleMoveMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Menu\BranchExplorerViewChangesetMenuOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Settings\OtherOptionsFoldout.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Menu\BranchExplorerLabelMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Inspector\Properties\Label\LabelPropertiesPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\BranchesList\PopupProgressBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\CompressingTreeList.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\AssetCopyPathOperation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\TableViewOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\Search\PropertyContentSearchIndex.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Zoom\UIElementsAnimator.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DiffScroll.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\SiblingReorderDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\SaveAssets.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorDrawing.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\SimpleTextSource.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Meta\MetaTreeHelpers.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\MergeViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DiffFilter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\IncomingChangesViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\SerializableMergeTabState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingMergeLinks\MergeLinkListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\UVCSToolbar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\UnityObject\UnityObjectContents.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\Dialogs\AddToCloudDriveDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Topbar\TopbarButtons.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Locks\LocksListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\IsCurrent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\ContentGroupHeaderRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CloudDriveWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\HeightTreeLineNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\SelectionMouseHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EditorProgressControls.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\TextSegmentReadOnlySectionProvider.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\LeftActionBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CredentialsDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Purged\PurgedRevisionControl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\EnableSwitchAndShelveFeatureDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetsTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessProgressControls.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\MessagePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Platform\PlatformHotkeyConfiguration.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Toolbar\ImageDiffToolbar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\VirtualCanvasFiller.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawSplitter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\CurrentLineHightlightRenderer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\PixelSnapHelpers.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextMate\TextMate.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\WindowStatusBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\TreeViewItemIds.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextUtilities.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Connections\Ellipse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\InputTextDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ComparisonMethodMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\DrawProgressForWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\DrawItemNameBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\BoolSetting.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Toolbar\ChannelOptionsView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextSegmentCollection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\SerializableChangesetsTabState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\BranchesTab_Operations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\ExtensionMethods.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\Dialogs\CreateLabelDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\IntPropertyFormatters.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Search\SearchResultBackgroundRenderer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\ContentPropertyRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\AssetUVCSOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\ChangesetCommentShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\LoadedTwiceMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\CreateWorkspaceView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\SimpleSegment.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AutoRefresh.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\SelectionSegment.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\Rope.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Options\DisplayOptions\DisplayOptionsPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DiffToolbarPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityPlasticTimer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawActionButtonWithMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Inspector\Properties\Branch\BranchPropertiesPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\ValidRepositoryName.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\LaunchTool.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\ContentToolbarPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\SceneView\DrawSceneOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\ApplicationDataPath.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\TreeHeaderSettings.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\GetChangesetsQuery.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\Operations\ToolbarOperationsShortcut.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\AssetContentControl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\EditorGUI.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\BranchesListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\SearchHighlight.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DiffGutter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\ListViewItemIds.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\UpdateReport\UpdateReportListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\IsExeVersion.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextSourceVersionProvider.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Api\UnityVersionControlApi.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\LineNumbersView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\DiffPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CreateWorkspace\CollaboratorsListViewHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\CheckinProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\CallbackOnDispose.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\UnityIncomingChangesTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingMergeLinks\MergeLinksListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSMenuItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Options\BranchExplorerOptionsWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\DocumentChangeEventArgs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Execute.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\AddMoveMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Purged\PurgedStatePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\DrawDirectoryResolutionPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\GetClientDiffInfos.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityThreadWaiter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\TextParagraphProperties.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\PropertyTreeBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorDiffBackgroundRenderer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CreateWorkspace\CreateWorkspaceDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UndoRedo\UndoRedoState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\Operations\UncontrolledPopupOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\ScreenResolution.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\SelectionLayer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UndoRedo\UndoRedoTextArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\GUIActionRunner.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\IBackgroundRenderer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Text\TextLine.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CreateWorkspace\CollaboratorsListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLineElementGenerator.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\DiffMessagePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\LineNumberMargin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\DiffTextViewBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\DrawProgressForDialogs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Welcome\MacOSConfigWorkaround.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\VisualElementExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessMergeViewLauncher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Shelves\ShelvesViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\GetChangesOverlayIcon.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CloudEdition\Welcome\CloudEditionWelcomeWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hub\CommandLineArguments.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hub\Operations\DownloadRepository.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\BuildGetEventExtraInfoFunction.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CredentialsUIImpl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\LabelsListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesTab_Operations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Connections\ConnectionPoints.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hashing\XxHash128.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Avatar\AvatarImages.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextSegment.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\Processor\UnityCloudProjectLinkMonitor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\SyntaxHighlight\TextMateExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\UnityObject\HierarchyOrderSorting.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\Painter2DExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\PropertyTreeNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\UI\CooldownWindowDelayer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\MeasureMaxWidth.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\SelectedObjectDataUpdater.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\FileReader.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\PopupWindowDrawing.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\SaveAction.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\ChangeCategoryTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\TestingPreference.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\BranchExplorerWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextAnchorNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawCopyableLabel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\BusyManager.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hashing\XxHash64.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\DrawGuiModeSwitcher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\DiffMergeColorThemeSetter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\CollabPlugin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\DrawCreateWorkspaceView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\MergeLinkShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\SideBarTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\ILineTracker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\DeleteChangeMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\ConflictResolutionState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\WeakEventManagerBase.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\DocumentTextWriter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\Processor\AssetsProcessor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualYPosition.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\ScrollBarVisibility.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\Dialogs\LabelChangesetDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Options\ConditionalFormat\RulePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Menu\BranchExplorerViewLinkMenuOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\DirectoryContentPanelMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Menu\BranchExplorerViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\AssetMenuOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityMenuItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\Filtering\ObjectContentFilters.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\GetRelativePath.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\BranchesList\BranchesListModel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\UpdateReport\UpdateReportLineListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\CollapsedLineSection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Search\SearchStrategyFactory.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Shelves\ShelveListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesStatusSuccessNotificationContent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Search\SearchPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\ProgressControlsForDialogs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Changelists\MoveToChangelistMenuBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesMultiColumnHeader.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\Filtering\ObjectDiffFilters.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\LabelListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\Swipe\SwipeImageView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\ChangeCategoryTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\CollabMigration\MigrateCollabProject.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\Cache\AssetStatusCache.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CreateWorkspace\CreateWorkspaceView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\OnionSkin\OnionSkinImageView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\HistoryListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DialogWithCheckBox.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\HandleMenuItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\HeightTreeNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\AttributeColor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\VisualLineTextSource.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ContentControlOptionsContextMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\IReadOnlySectionProvider.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\ChannelCertificateUiImpl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BrowseRepository\BrowseRepositoryViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\TreeHeaderColumns.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\RopeNode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\BrExSearchField.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\WebApi\OrganizationCredentials.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Indentation\CSharp\DocumentAccessor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\IncomingChangesTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CloudDrivePlugin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\SaveChangesPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawActionToolbar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\EditingCommandHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\ObjectDiffGrouping.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Dialogs\CreateChangelistDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\GetProposedOrganizationProject.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hub\Operations\CreateWorkspace.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\ThreadWaiterRegistry.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hub\ProcessHubCommand.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\AssetReloadNotifier.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\ToolbarController.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\AssetsSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\Empty.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\AssetStatus.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\DrawMergeOverview.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Settings\ShelveAndSwitchOptionsFoldout.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\DocumentChangedEventArgs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\ObjectExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\LinkElementGenerator.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\BranchesList\BranchesTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessGluonUpdateReport.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\ViewSwitcher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Gluon\IncomingChangesTreeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\BranchGeometry.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Shelves\ShelvesSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\IsExeAvailable.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\Property\PropertyContent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\Dialogs\CreateBranchDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\ContentHeaderRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Locks\DrawLocksListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WorkspaceWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Welcome\WelcomeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\ContentRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Api\UnityVersionControlUiApi.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSPlugin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\IUndoableOperation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Indentation\CSharp\CSharpIndentationStrategy.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Properties\CommentsPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Changelists\ChangelistMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\ShowWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\ObjectDiff.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorOptionsMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawActionButton.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\RightActionBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\EmptyStatePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\PackageInfo.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\ChangesetByChangesetDiffPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\Settings\PlasticProjectSettingsProvider.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Platform\TextInputEventArgs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\ChangeTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\LoadingSpinner.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\OptionsContextMenuButton.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\ApplyShelveWithConflictsQuestionerBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Errors\ErrorsListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\IgnoredProperties.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\DrawHierarchyOverlay.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Locks\LocksSelector.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\SelftThrottlingWorker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ContentControl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\Cache\LocalStatusCache.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WebApi\CredentialsResponse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\IncomingChanges.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\BrExConnectionRectangle.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\StringSegment.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Platform\KeyGesture.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\DiffTreeViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Toolbar\ImageModeSwitcherView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\UnityObjectDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextEditorOptions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessUpdateReport.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextMate\TextEditorModel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\ObserveAddRemoveCollection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WebApi\TokenExchangeResponse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hashing\NonCryptographicHashAlgorithm.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\GoToLineDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DiffPropertyRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Welcome\GetInstallerTmpFileName.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\ItemsGridView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Settings\DiffAndMergeOptionsFoldout.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetExplorerView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\ProjectViewCloudDriveAssetMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\Operations\ControlledPopupOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\GetWindowIfOpened.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\NullSafeCollection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Locks\LocksTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\ChangeCategoryTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\MouseEvents.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Welcome\WelcomeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Dialogs\EmptyCommentDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\ExternalLink.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\ColumnShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextAnchor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\UndoOperationGroup.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\UnityObject\SceneRootsReader.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\ChangesetByChangesetListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Text\TextFormatter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\SavedGUIState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\FileSystemOperation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EntryBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\DrawTexture.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\DateFilter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\MergeOptionsDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\BranchesViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessGluonViewHost.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WebApi\ErrorResponse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WebApi\SubscriptionDetailsResponse.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\Tree\CloudWorkspacesTreeViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\MoveDeleteMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\PlasticExeLauncher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\ItemsGridSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\SearchPanelLocalization.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Settings\PendingChangesOptionsFoldout.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Property\PropertyTreeWalker.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\WriteLogConfiguration.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\ParentChangeDiffs.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\NewLineFinder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSPluginIsEnabledPreference.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\GUIContentNotification.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\Selection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\ToolConfig.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\ShelvePendingChangesDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Menu\LinkMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Attributes\AttributePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\MergeViewFileConflictMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\LaunchPackageManager.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\CenteredContentPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\GetPlasticShortcut.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawUserIcon.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\Meta\MetaFileContents.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\MergeViewDirectoryConflictMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ContributorsHeaderPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CreateWorkspace\CollaboratorsListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\EditorUtility.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\DocumentChangeOperation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\SplitterGUILayout.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\EditorGUIUtility.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CreateWorkspace\CollaboratorsMultiColumnHeader.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CloudDriveMenuItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\Differences\DifferencesView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Dialogs\FilterRulesConfirmationDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessViewSwitcher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EditorWindowFocus.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\ApplyShelveReport.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\ImportInProjectDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\DeleteMoveMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\IFreezable.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\ColorizingTransformer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Topbar\Breadcrumb.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ActionBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Fonts.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UnityPlasticDllVersion.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\SceneManagement\PrefabStageExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\CheckUnityException.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hub\Operations\OperationParams.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BrowseRepository\BrowseRepositoryHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\UpdateReport\UpdateReportDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\ChangesetShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\LayerPosition.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\CreatedChangesetData.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Avatar\AvatarGenerator.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextEditorColors.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\Caret.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\IServiceContainer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\SimpleSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\ParentLinkShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\CloudWorkspacesView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\CommentArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\ProcessItemsGridViewEvent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\FindTool.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CloudEdition\Welcome\OrganizationPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\ZIndex.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\BranchExplorerEmptyStatePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Locks\LocksListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\BranchCaptionShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssemblyInfo.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\QueryVisualElementsExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\ScrollSummaryView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\CalcTextSize.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\BranchShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\RepaintEditor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Game\EasterEggDetector.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\TreeViewExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\ImageDiffMode.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\IntSetting.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Filters\FiltersPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Attributes\ApplyAttributeView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\HomeImageOverlay.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\BranchesListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\MultiSelectDropdown.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CloudEdition\Welcome\ExternalUrlOpener.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\PendingChangesTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\IIncomingChangesTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Inspector\InspectorAssetSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\DrawProgressForViews.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\DrawProjectOverlay.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\Dialogs\LaunchDependenciesDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\BranchesList\NoBranchesEmptyState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\EvilTwinMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\IncomingChangesNotification.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\Tree\CloudWorkspacesTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CloudEdition\Welcome\WaitingSignInPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\Dialogs\RepositoriesListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Indentation\IIndentationStrategy.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\KeyboardEvents.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\DiffValueDisplay.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\MergeCategoryTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\LabelShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\AbstractMargin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\ThrowUtils.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\SerializableHistoryTabState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Inspector\DrawInspectorOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\MergeTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\ProgressControlsForViews.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\EmptyStateView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\ImageDiffControl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Options\ConditionalFormat\FiltersAndConditionalFormatPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\ProgressControlsForWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\FileIdReader.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\AssetsPath.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\CharacterHit.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextMate\DocumentSnapshot.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\Layer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Attributes\AttributesPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\UndoStack.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\AssetOverlay.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DiffTextViewContextMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\Filtering\ObjectContentOptions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\DrawTextBlockWithLink.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\QuadTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Content\ContentRowElement.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\ChangeCategoryTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\AvatarColor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DraftStorage.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\Dialogs\GetRestorePathDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Platform\KeyModifiers.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessGluonUpdateProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Virtualization\ChangesetParentLinkVirtualShape.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\ConfirmContinueWithPendingChangesDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\GoToLineDialogBody.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\EditorProgressBar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\Meta\MetaPropertyTreeBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\FindWorkspace.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\DeleteWorkspaceDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\SortOrderComparer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\ResponseType.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\CloudEdition\Welcome\SignInPanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessRefreshView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\DocumentColorizingTransformer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Diff\ClientDiffTreeViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\CommentTextArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\DiffSplitter.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\UnityObject\ObjectDiffSorting.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\Tree\CloudWorkspacesSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Drawing\Shapes\HomeGeometry.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\Dialogs\RepositoryListViewItem.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\CaretLayer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\SerializableBranchesTabState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Tree\TreeViewSessionState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Search\ISearchStrategy.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\SelectionColorizer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Zoom\BrExPan.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\LoadingSpinner.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Properties\CommentTextArea.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Labels\LabelsTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\TeamEdition\TeamEditionConfigurationWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Common\SearchMatcher.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\PopupWindow\ControlledPopupWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Menu\BranchExplorerViewBranchMenuOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Changesets\ChangesetsViewMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\FindEditorWindow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\ConfigurePartialWorkspace.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Hub\ParseArguments.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\DownloadPlasticExeDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\Menu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextDocumentWeakEventManager.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Editing\NoReadOnlySections.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\RefreshAsset.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\IImageDiffView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UVCSToolbar\UVCSToolbarButtonData.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\BackgroundGeometryBuilder.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Inspector\Properties\PropertiesViewer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetOverlays\Cache\LockStatusCache.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Rendering\ITextRunConstructionContext.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\INotificationContent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DiffRow.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\RefreshAsset.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\UpdateReport\UpdateReportListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\PendingChanges\UnityPendingChangesTree.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\XxHash128HashingAlgorithm.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Merge\Developer\DirectoryConflicts\ChangeDeleteMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\GenericMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextMate\TextTransformation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\FindReferenceChangeset.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\TextLocation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\Progress\OperationProgressData.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\_Deprecated\PlasticPlugin.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\CreateWorkspace\CreateWorkspacePanel.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\WaitForPendingOperations.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Branch\BranchesTab.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Topbar\Topbar.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\DiffRowElement.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Gluon\UpdateReport\UpdateReportListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityStyles.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\BranchExplorerViewer.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Tool\ToolConstants.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Welcome\DownloadAndInstallOperation.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityInternals\UnityEditor\EditorWindowExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\Locks\LocksListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\PropertyChangedWeakEventManager.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\TextEditorExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CloudDrive\Workspaces\DirectoryContent\ProcessDragEvent.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\CreateWorkspaceViewState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Developer\UpdateReport\UpdateReportListView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Zoom\EdgePoint.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Text\EncodingMenu.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UnityEvents.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Game\BranchRunnerGame.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\Search\PropertyDiffSearchIndex.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetMenu\HierarchyViewAssetSelection.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\SelectNewCodeReviewBehavior.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UIElements\UIElementsExtensions.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\AssetsUtils\Processor\WorkspaceOperationsMonitor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Image\Views\ImageViewer\ImageView.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Configuration\MissingEncryptionPasswordPromptHandler.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\History\HistoryListHeaderState.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\BranchExplorer\Options\ConditionalFormat\RuleData.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Views\CreateWorkspace\Dialogs\CreateRepositoryDialog.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\UI\UndoRedo\UndoRedoHelper.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\TextEditor.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Diff\Asset\Diff\AssetDiffControl.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Utils\DelayedEvents.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Headless\HeadlessUpdateProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\CodeEditor\Document\ITextSource.cs" />
  </ItemGroup>
  <ItemGroup>
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\DownloadPlasticExeDialog.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\WaitingSignInPanel.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\TabView.uxml" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\ProgressControlsForDialogs.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\WaitingSignInPanel.uxml" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\SignInWithEmailPanel.uxml" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\SignInWithEmailPanel.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\OrganizationPanel.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\TeamEditionConfigurationWindow.uxml" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\OrganizationPanel.uxml" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\SignInPanel.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\SignInPanel.uxml" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\TabView.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Unity.PlasticSCM.Editor.asmdef" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\TeamEditionConfigurationWindow.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\DownloadPlasticExeDialog.uxml" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Styles\Base.uss" />
    <None Include="Library\PackageCache\com.unity.collab-proxy@4628d2ba6ea4\Editor\Assets\Layouts\ProgressControlsForDialogs.uxml" />
  </ItemGroup>
  <ItemGroup>
    <Reference Include="UnityEngine">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AMDModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AMDModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ARModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ARModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AccessibilityModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AccessibilityModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AdaptivePerformanceModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AdaptivePerformanceModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AndroidJNIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AndroidJNIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AnimationModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AnimationModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AssetBundleModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AssetBundleModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.AudioModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.AudioModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ClothModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ClothModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ClusterInputModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ClusterInputModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ClusterRendererModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ClusterRendererModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ContentLoadModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ContentLoadModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.CoreModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.CoreModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.CrashReportingModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.CrashReportingModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.DSPGraphModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.DSPGraphModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.DirectorModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.DirectorModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.GIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.GIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.GameCenterModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.GameCenterModule.dll</HintPath>
      <Private>False</Pri
```
