# code — Part 34


## `HFDownloader.csproj`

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
    <AssemblyName>HFDownloader</AssemblyName>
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
    <AllowUnsafeBlocks>False</AllowUnsafeBlocks>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Release|AnyCPU' ">
    <DebugType>pdbonly</DebugType>
    <Optimize>true</Optimize>
    <OutputPath>Temp\bin\Release\</OutputPath>
    <ErrorReport>prompt</ErrorReport>
    <WarningLevel>4</WarningLevel>
    <NoWarn>0169;USG0001</NoWarn>
    <AllowUnsafeBlocks>False</AllowUnsafeBlocks>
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
    <UnityProjectType>Game:1</UnityProjectType>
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
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\HFDownloader.GetInfo.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\HFDownloader.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\HFDownloader.DownloadFile.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\Common\ModelInfo.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\IGroupedProgress.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\Modified\Logging.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\HFGlobalConfig.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\Modified\HttpUtility.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\AssemblyInfo.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\Common\RepoSibling.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\Common\HfFileMetadata.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\HFDownloader.DownloadSnapshot.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\Modified\HttpEncoder.cs" />
    <Compile Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\Utils.cs" />
  </ItemGroup>
  <ItemGroup>
    <None Include="Library\PackageCache\com.unity.ai.assistant@43cad7a9f577\Editor\Unity.AI.Search.Editor\ThirdParty\HuggingfaceHub\HFDownloader.asmdef" />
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
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.GraphicsStateCollectionSerializerModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.GraphicsStateCollectionSerializerModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.GridModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.GridModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.HierarchyModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.HierarchyModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.HierarchyCoreModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.HierarchyCoreModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.HotReloadModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.HotReloadModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.IMGUIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.IMGUIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.IdentifiersModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.IdentifiersModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ImageConversionModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ImageConversionModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.InputModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.InputModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.InputForUIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.InputForUIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.InputLegacyModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.InputLegacyModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.InsightsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.InsightsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.JSONSerializeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.JSONSerializeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.LocalizationModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.LocalizationModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.MarshallingModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.MarshallingModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.MultiplayerModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.MultiplayerModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.NVIDIAModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.NVIDIAModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ParticleSystemModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ParticleSystemModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.PerformanceReportingModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.PerformanceReportingModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.PhysicsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.PhysicsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.Physics2DModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.Physics2DModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.PhysicsBackendPhysXModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.PhysicsBackendPhysXModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.PropertiesModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.PropertiesModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.RenderAs2DModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.RenderAs2DModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.RuntimeInitializeOnLoadManagerInitializerModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.RuntimeInitializeOnLoadManagerInitializerModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ScreenCaptureModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ScreenCaptureModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ShaderRuntimeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ShaderRuntimeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.ShaderVariantAnalyticsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.ShaderVariantAnalyticsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.SharedInternalsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.SharedInternalsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.SpriteMaskModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.SpriteMaskModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.SpriteShapeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.SpriteShapeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.StreamingModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.StreamingModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.SubstanceModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.SubstanceModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.SubsystemsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.SubsystemsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TLSModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.TLSModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TerrainModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.TerrainModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TerrainPhysicsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.TerrainPhysicsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TextCoreFontEngineModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.TextCoreFontEngineModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TextCoreTextEngineModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.TextCoreTextEngineModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TextRenderingModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.TextRenderingModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TilemapModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.TilemapModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UIElementsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UIElementsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UmbraModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UmbraModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityAnalyticsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityAnalyticsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityAnalyticsCommonModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityAnalyticsCommonModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityConnectModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityConnectModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityConsentModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityConsentModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityCurlModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityCurlModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityWebRequestModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityWebRequestModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityWebRequestAssetBundleModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityWebRequestAssetBundleModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityWebRequestAudioModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityWebRequestAudioModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityWebRequestTextureModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityWebRequestTextureModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UnityWebRequestWWWModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.UnityWebRequestWWWModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.VFXModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.VFXModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.VRModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.VRModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.VectorGraphicsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.VectorGraphicsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.VehiclesModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.VehiclesModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.VideoModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.VideoModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.VirtualTexturingModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.VirtualTexturingModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.WindModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.WindModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.XRModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEngine.XRModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.AccessibilityModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.AccessibilityModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.AdaptivePerformanceModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.AdaptivePerformanceModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.AssetComplianceModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.AssetComplianceModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.BuildProfileModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.BuildProfileModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.ClothModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.ClothModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.CoreBusinessMetricsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreBusinessMetricsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.CoreModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.DeviceSimulatorModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.DeviceSimulatorModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.DiagnosticsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.DiagnosticsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.EditorToolbarModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.EditorToolbarModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.EmbreeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.EmbreeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.GIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.GIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.GraphViewModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.GraphViewModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.GraphicsStateCollectionSerializerModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.GraphicsStateCollectionSerializerModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.GridAndSnapModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.GridAndSnapModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.GridModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.GridModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.HierarchyModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.HierarchyModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.MediaModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.MediaModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.MultiplayerModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.MultiplayerModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.Physics2DModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.Physics2DModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.PhysicsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.PhysicsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.PlayModeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.PlayModeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.PresetsUIModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.PresetsUIModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.PropertiesModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.PropertiesModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.QuickInstallModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.QuickInstallModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.QuickSearchModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.QuickSearchModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.SafeModeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.SafeModeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.SceneTemplateModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.SceneTemplateModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.SceneViewModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.SceneViewModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.ShaderBuildSettingsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.ShaderBuildSettingsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.ShaderCompilationModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.ShaderCompilationModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.ShaderFoundryModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.ShaderFoundryModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.SketchUpModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.SketchUpModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.SpriteMaskModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.SpriteMaskModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.SpriteShapeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.SpriteShapeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.SubstanceModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.SubstanceModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.TerrainModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.TerrainModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.TextCoreFontEngineModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.TextCoreFontEngineModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.TextCoreTextEngineModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.TextCoreTextEngineModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.TextRenderingModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.TextRenderingModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.TilemapModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.TilemapModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.TreeModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.TreeModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UIAutomationModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.UIAutomationModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UIBuilderModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.UIBuilderModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UIElementsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.UIElementsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UIElementsSamplesModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.UIElementsSamplesModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UIToolkitAuthoringModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.UIToolkitAuthoringModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UmbraModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.UmbraModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UnityConnectModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.UnityConnectModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.VFXModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.VFXModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.VectorGraphicsModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.VectorGraphicsModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.VideoModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.VideoModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.XRModule">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEngine\UnityEditor.XRModule.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.Graphs">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\Managed\UnityEditor.Graphs.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.WindowsStandalone.Extensions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\PlaybackEngines\WindowsStandaloneSupport\UnityEditor.WindowsStandalone.Extensions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="nunit.framework">
      <HintPath>Library\PackageCache\com.unity.ext.nunit@d8c07649098d\net40\unity-custom\nunit.framework.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="Newtonsoft.Json">
      <HintPath>Library\PackageCache\com.unity.nuget.newtonsoft-json@4dfd81071c64\Runtime\Newtonsoft.Json.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="mscorlib">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\mscorlib.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Core">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Core.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Serialization">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Runtime.Serialization.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Xml.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml.Linq">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Xml.Linq.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Numerics">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Numerics.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Numerics.Vectors">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Numerics.Vectors.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.Http">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Net.Http.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.Compression">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.IO.Compression.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="Microsoft.CSharp">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Microsoft.CSharp.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Data">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Data.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Data.DataSetExtensions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Data.DataSetExtensions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Drawing">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Drawing.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.Compression.FileSystem">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.IO.Compression.FileSystem.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ComponentModel.Composition">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.ComponentModel.Composition.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Transactions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\System.Transactions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="Microsoft.Win32.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\Microsoft.Win32.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="netstandard">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\netstandard.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.AppContext">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.AppContext.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Buffers">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Buffers.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Collections.Concurrent">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Collections.Concurrent.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Collections">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Collections.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Collections.NonGeneric">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Collections.NonGeneric.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Collections.Specialized">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Collections.Specialized.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ComponentModel.Annotations">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ComponentModel.Annotations.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ComponentModel">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ComponentModel.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ComponentModel.EventBasedAsync">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ComponentModel.EventBasedAsync.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ComponentModel.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ComponentModel.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ComponentModel.TypeConverter">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ComponentModel.TypeConverter.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Console">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Console.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Data.Common">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Data.Common.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.Contracts">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.Contracts.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.Debug">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.Debug.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.FileVersionInfo">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.FileVersionInfo.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.Process">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.Process.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.StackTrace">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.StackTrace.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.TextWriterTraceListener">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.TextWriterTraceListener.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.Tools">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.Tools.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Diagnostics.TraceSource">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Diagnostics.TraceSource.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Drawing.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Drawing.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Dynamic.Runtime">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Dynamic.Runtime.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Globalization.Calendars">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Globalization.Calendars.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Globalization">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Globalization.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Globalization.Extensions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Globalization.Extensions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.Compression.ZipFile">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.Compression.ZipFile.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.FileSystem">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.FileSystem.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.FileSystem.DriveInfo">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.FileSystem.DriveInfo.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.FileSystem.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.FileSystem.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.FileSystem.Watcher">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.FileSystem.Watcher.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.IsolatedStorage">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.IsolatedStorage.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.MemoryMappedFiles">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.MemoryMappedFiles.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.Pipes">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.Pipes.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.IO.UnmanagedMemoryStream">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.IO.UnmanagedMemoryStream.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Linq">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Linq.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Linq.Expressions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Linq.Expressions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Linq.Parallel">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Linq.Parallel.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Linq.Queryable">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Linq.Queryable.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Memory">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Memory.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.Http.Rtc">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.Http.Rtc.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.NameResolution">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.NameResolution.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.NetworkInformation">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.NetworkInformation.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.Ping">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.Ping.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.Requests">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.Requests.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.Security">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.Security.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.Sockets">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.Sockets.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.WebHeaderCollection">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.WebHeaderCollection.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.WebSockets.Client">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.WebSockets.Client.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Net.WebSockets">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Net.WebSockets.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ObjectModel">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ObjectModel.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Reflection.DispatchProxy">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Reflection.DispatchProxy.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Reflection">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Reflection.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Reflection.Emit">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Reflection.Emit.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Reflection.Emit.ILGeneration">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Reflection.Emit.ILGeneration.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Reflection.Emit.Lightweight">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Reflection.Emit.Lightweight.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Reflection.Extensions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Reflection.Extensions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Reflection.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Reflection.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Resources.Reader">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Resources.Reader.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Resources.ResourceManager">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Resources.ResourceManager.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Resources.Writer">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Resources.Writer.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.CompilerServices.VisualC">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.CompilerServices.VisualC.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Extensions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.Extensions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Handles">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.Handles.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.InteropServices">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.InteropServices.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.InteropServices.RuntimeInformation">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.InteropServices.RuntimeInformation.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.InteropServices.WindowsRuntime">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.InteropServices.WindowsRuntime.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Numerics">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.Numerics.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Serialization.Formatters">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.Serialization.Formatters.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Serialization.Json">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.Serialization.Json.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Serialization.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.Serialization.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Runtime.Serialization.Xml">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Runtime.Serialization.Xml.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.Claims">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.Claims.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.Cryptography.Algorithms">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.Cryptography.Algorithms.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.Cryptography.Csp">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.Cryptography.Csp.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.Cryptography.Encoding">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.Cryptography.Encoding.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.Cryptography.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.Cryptography.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.Cryptography.X509Certificates">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.Cryptography.X509Certificates.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.Principal">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.Principal.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Security.SecureString">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Security.SecureString.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ServiceModel.Duplex">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ServiceModel.Duplex.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ServiceModel.Http">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ServiceModel.Http.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ServiceModel.NetTcp">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ServiceModel.NetTcp.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ServiceModel.Primitives">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ServiceModel.Primitives.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ServiceModel.Security">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ServiceModel.Security.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Text.Encoding">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Text.Encoding.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Text.Encoding.Extensions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Text.Encoding.Extensions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Text.RegularExpressions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Text.RegularExpressions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading.Overlapped">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.Overlapped.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading.Tasks">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.Tasks.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading.Tasks.Extensions">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.Tasks.Extensions.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading.Tasks.Parallel">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.Tasks.Parallel.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading.Thread">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.Thread.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading.ThreadPool">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.ThreadPool.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Threading.Timer">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Threading.Timer.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.ValueTuple">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.ValueTuple.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml.ReaderWriter">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Xml.ReaderWriter.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml.XDocument">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Xml.XDocument.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml.XmlDocument">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Xml.XmlDocument.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml.XmlSerializer">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Xml.XmlSerializer.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml.XPath">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Xml.XPath.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="System.Xml.XPath.XDocument">
      <HintPath>C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Data\UnityReferenceAssemblies\unity-4.8-api\Facades\System.Xml.XPath.XDocument.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.UI">
      <HintPath>Library\ScriptAssemblies\UnityEngine.UI.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.UI">
      <HintPath>Library\ScriptAssemblies\UnityEditor.UI.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEditor.TestRunner">
      <HintPath>Library\ScriptAssemblies\UnityEditor.TestRunner.dll</HintPath>
      <Private>False</Private>
    </Reference>
    <Reference Include="UnityEngine.TestRunner">
      <HintPath>Library\ScriptAssemblies\UnityEngine.TestRunner.dll</HintPath>
      <Private>False</Private>
    </Reference>
  </ItemGroup>
  <ItemGroup>
  </ItemGroup>
  <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />
  <ItemGroup>
    <ProjectCapability Remove="LaunchProfiles" />
    <ProjectCapability Remove="SharedProjectReferences" />
    <ProjectCapability Remove="ReferenceManagerSharedProjects" />
    <ProjectCapability Remove="ProjectReferences" />
    <ProjectCapability Remove="ReferenceManagerProjects" />
    <ProjectCapability Remove="COMReferences" />
    <ProjectCapability Remove="ReferenceManagerCOM" />
    <ProjectCapability Remove="AssemblyReferences" />
    <ProjectCapability Remove="ReferenceManagerAssemblies" />
  </ItemGroup>
</Project>

```

## `Tests/EditMode/EquipmentDomainTests.cs`

```csharp
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TheLastSasak.Items.Equipment;

namespace TheLastSasak.Tests.EditMode
{
    [TestFixture]
    public class EquipmentDomainTests
    {
        private ItemTestFixtureBuilder _builder;

        [SetUp]
        public void SetUp()
        {
            _builder = new ItemTestFixtureBuilder();
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Dispose();
        }

        [Test]
        public void E01_EquipWeapon1_ActivatesSlot1WhenOwned()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            rig.Inventory.TryAddItem(klewang);

            bool equipped = rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);

            Assert.IsTrue(equipped);
            Assert.AreEqual(klewang, rig.Equipment.State.WeaponSlot1);
            Assert.AreEqual(WeaponSlotType.Slot1, rig.Equipment.ActiveWeaponSlot);
            Assert.AreEqual(klewang, rig.Equipment.ActiveWeapon);
        }

        [Test]
        public void E02_EquipWeapon2_StoresInSlot2Independently()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var pedang = _builder.CreateWeapon("weapon.pedang_cepat", "Pedang Cepat", "PedangCepatVisual");
            rig.Inventory.TryAddItem(klewang);
            rig.Inventory.TryAddItem(pedang);

            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);
            bool equipped2 = rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot2, pedang);

            Assert.IsTrue(equipped2);
            Assert.AreEqual(pedang, rig.Equipment.State.WeaponSlot2);
            Assert.AreEqual(WeaponSlotType.Slot1, rig.Equipment.ActiveWeaponSlot);
        }

        [Test]
        public void E03_SwitchWeapon_ChangesActiveSlotAndWeapon()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var pedang = _builder.CreateWeapon("weapon.pedang_cepat", "Pedang Cepat", "PedangCepatVisual");
            rig.Inventory.TryAddItem(klewang);
            rig.Inventory.TryAddItem(pedang);

            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);
            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot2, pedang);

            bool switched = rig.Equipment.TrySwitchWeaponSlot(WeaponSlotType.Slot2);

            Assert.IsTrue(switched);
            Assert.AreEqual(WeaponSlotType.Slot2, rig.Equipment.ActiveWeaponSlot);
            Assert.AreEqual(pedang, rig.Equipment.ActiveWeapon);
        }

        [Test]
        public void E04_WeaponVisual_TogglesSceneAuthoredSocketsOnSwitch()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var pedang = _builder.CreateWeapon("weapon.pedang_cepat", "Pedang Cepat", "PedangCepatVisual");
            rig.Inventory.TryAddItem(klewang);
            rig.Inventory.TryAddItem(pedang);

            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);
            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot2, pedang);

            Assert.IsTrue(rig.WeaponSlot01Root.activeSelf);
            Assert.IsFalse(rig.WeaponSlot02Root.activeSelf);

            rig.Equipment.TrySwitchWeaponSlot(WeaponSlotType.Slot2);

            Assert.IsFalse(rig.WeaponSlot01Root.activeSelf);
            Assert.IsTrue(rig.WeaponSlot02Root.activeSelf);
        }

        [Test]
        public void E05_AttackDefinition_CombatReceiverReceivesMatchingComboChain()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var pedang = _builder.CreateWeapon("weapon.pedang_cepat", "Pedang Cepat", "PedangCepatVisual");
            rig.Inventory.TryAddItem(klewang);
            rig.Inventory.TryAddItem(pedang);

            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);
            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot2, pedang);
            Assert.AreEqual(klewang, rig.CombatReceiver.ActiveLoadout);

            rig.Equipment.TrySwitchWeaponSlot(WeaponSlotType.Slot2);
            Assert.AreEqual(pedang, rig.CombatReceiver.ActiveLoadout);
            Assert.AreSame(pedang.ComboChain, rig.CombatReceiver.ActiveLoadout.ComboChain);
        }

        [Test]
        public void E06_Animator_AppliesWeaponAnimatorOverrideOnSwitch()
        {
            var rig = _builder.CreatePlayerRig();
            var overrideCtrl = _builder.Track(new AnimatorOverrideController());
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual", overrideCtrl: overrideCtrl);
            rig.Inventory.TryAddItem(klewang);

            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);

            Assert.AreSame(overrideCtrl, rig.Animator.runtimeAnimatorController);
        }

        [Test]
        public void E07_SwitchDuringAttack_RejectedWhenActionGateDisallows()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var pedang = _builder.CreateWeapon("weapon.pedang_cepat", "Pedang Cepat", "PedangCepatVisual");
            rig.Inventory.TryAddItem(klewang);
            rig.Inventory.TryAddItem(pedang);

            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);
            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot2, pedang);

            // Simulasi pemain sedang menyerang
            rig.ActionGate.AllowSwitch = false;
            bool switched = rig.Equipment.TrySwitchWeaponSlot(WeaponSlotType.Slot2);

            Assert.IsFalse(switched);
            Assert.AreEqual(WeaponSlotType.Slot1, rig.Equipment.ActiveWeaponSlot);
        }

        [Test]
        public void E08_EquipUnownedItem_RejectedWhenNotInInventory()
        {
            var rig = _builder.CreatePlayerRig();
            var unownedKlewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("tidak dimiliki di Inventory"));
            bool equipped = rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, unownedKlewang);

            Assert.IsFalse(equipped);
            Assert.IsNull(rig.Equipment.ActiveWeapon);
        }

        [Test]
        public void E09_InvalidEquipmentType_MaterialRejectedByTransactionHandler()
        {
            var rig = _builder.CreatePlayerRig();
            var material = _builder.CreateMaterial("material.serpihan_roh", "Serpihan Roh", 10);
            rig.Inventory.TryAddItem(material, 1);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("tidak dapat dipasang"));
            bool result = rig.TransactionHandler.TryEquipFromInventory(material);

            Assert.IsFalse(result);
        }

        [Test]
        public void E10_ArmorEquip_UpdatesEquippedStateAndRendererMaterial()
        {
            var rig = _builder.CreatePlayerRig();
            var armorMat = _builder.Track(new Material(Shader.Find("Standard")));
            var besiAmbat = _builder.CreateArmor("armor.besi_ambat", "Besi Ambat", armorMat);
            rig.Inventory.TryAddItem(besiAmbat);

            bool equipped = rig.Equipment.TryEquipArmor(besiAmbat);

            Assert.IsTrue(equipped);
            Assert.AreEqual(besiAmbat, rig.Equipment.EquippedArmor);
            Assert.AreSame(armorMat, rig.ArmorRenderer.sharedMaterial);
        }
    }
}
```

## `Tests/EditMode/InventoryDomainTests.cs`

```csharp
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TheLastSasak.Items.Inventory;
using TheLastSasak.Items.Loot;

namespace TheLastSasak.Tests.EditMode
{
    [TestFixture]
    public class InventoryDomainTests
    {
        private ItemTestFixtureBuilder _builder;

        [SetUp]
        public void SetUp()
        {
            _builder = new ItemTestFixtureBuilder();
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Dispose();
        }

        [Test]
        public void I01_AddItem_ValidItemAddedToFirstAvailableSlot()
        {
            var inv = new InventoryController(20);
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");

            bool result = inv.TryAddItem(klewang, 1);

            Assert.IsTrue(result);
            Assert.IsTrue(inv.HasItem(klewang));
            Assert.AreEqual(1, inv.GetItemCount(klewang));
            Assert.AreEqual(1, inv.Model.GetUsedSlotCount());
        }

        [Test]
        public void I02_StackItem_IncreasesQuantityInExistingSlot()
        {
            var inv = new InventoryController(20);
            var shard = _builder.CreateMaterial("material.serpihan_roh", "Serpihan Roh", maxStack: 10);

            inv.TryAddItem(shard, 3);
            inv.TryAddItem(shard, 4);

            Assert.AreEqual(7, inv.GetItemCount(shard));
            Assert.AreEqual(1, inv.Model.GetUsedSlotCount());
        }

        [Test]
        public void I03_MaxStack_OverflowsIntoNewSlot()
        {
            var inv = new InventoryController(20);
            var shard = _builder.CreateMaterial("material.serpihan_roh", "Serpihan Roh", maxStack: 5);

            bool added = inv.TryAddItem(shard, 8, out int amountAdded);

            Assert.IsTrue(added);
            Assert.AreEqual(8, amountAdded);
            Assert.AreEqual(2, inv.Model.GetUsedSlotCount());
            Assert.AreEqual(5, inv.GetSlots()[0].Quantity);
            Assert.AreEqual(3, inv.GetSlots()[1].Quantity);
        }

        [Test]
        public void I04_InventoryFull_SafelyRejectsOverflowWithoutDataLoss()
        {
            var inv = new InventoryController(capacity: 2);
            var matA = _builder.CreateMaterial("material.a", "Mat A", maxStack: 2);
            var matB = _builder.CreateMaterial("material.b", "Mat B", maxStack: 2);

            inv.TryAddItem(matA, 2);
            inv.TryAddItem(matB, 2);

            bool rejected = inv.TryAddItem(matA, 1, out int addedWhenFull);

            Assert.IsFalse(rejected);
            Assert.AreEqual(0, addedWhenFull);
            Assert.AreEqual(2, inv.GetItemCount(matA));
            Assert.AreEqual(2, inv.GetItemCount(matB));
        }

        [Test]
        public void I05_RemoveItem_ReducesQuantityAndRejectsInsufficientStockAtomically()
        {
            var inv = new InventoryController(20);
            var shard = _builder.CreateMaterial("material.serpihan_roh", "Serpihan Roh", maxStack: 10);
            inv.TryAddItem(shard, 5);

            // Permintaan melebihi stok harus ditolak tanpa mengubah jumlah
            bool overRemove = inv.TryRemoveItem(shard, 6);
            Assert.IsFalse(overRemove);
            Assert.AreEqual(5, inv.GetItemCount(shard));

            // Penghapusan sebagian yang valid
            bool partialRemove = inv.TryRemoveItem(shard, 3);
            Assert.IsTrue(partialRemove);
            Assert.AreEqual(2, inv.GetItemCount(shard));

            // Penghapusan seluruh sisa mengosongkan slot
            bool fullRemove = inv.TryRemoveItem(shard, 2);
            Assert.IsTrue(fullRemove);
            Assert.IsFalse(inv.HasItem(shard));
            Assert.AreEqual(0, inv.Model.GetUsedSlotCount());
        }

        [Test]
        public void I06_InvalidItem_NullOrZeroQuantityRejected()
        {
            var inv = new InventoryController(20);
            var shard = _builder.CreateMaterial("material.serpihan_roh", "Serpihan Roh", maxStack: 5);

            Assert.IsFalse(inv.TryAddItem(null, 1));
            Assert.IsFalse(inv.TryAddItem(shard, 0));
            Assert.IsFalse(inv.TryAddItem(shard, -3));
            Assert.AreEqual(0, inv.Model.GetUsedSlotCount());
        }

        [Test]
        public void I07_DuplicateId_CatalogDetectsAndLogsError()
        {
            var w1 = _builder.CreateWeapon("weapon.klewang", "Klewang A", "KlewangVisual");
            var w2 = _builder.CreateWeapon("weapon.klewang", "Klewang Duplikat", "KlewangVisual");
            var catalog = _builder.CreateCatalog(w1, w2);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("DUPLIKAT ItemId"));
            catalog.ValidateCatalog();
        }

        [Test]
        public void I08_CurrencySeparation_SoulsRoutedToWalletNotInventory()
        {
            var rig = _builder.CreatePlayerRig();
            var soulsLoot = _builder.CreateLoot("loot.souls_50", LootRewardType.Currency, amount: 50);

            bool collected = rig.LootCollector.TryCollectLoot(soulsLoot, 50, out int consumed);

            Assert.IsTrue(collected);
            Assert.AreEqual(50, consumed);
            Assert.AreEqual(50, rig.WalletAndExp.Souls);
            Assert.AreEqual(0, rig.Inventory.Controller.Model.GetUsedSlotCount());
        }

        [Test]
        public void I09_ExpSeparation_ExpRoutedToExperienceSystemNotInventory()
        {
            var rig = _builder.CreatePlayerRig();
            var expLoot = _builder.CreateLoot("loot.exp_100", LootRewardType.Experience, amount: 100);

            bool collected = rig.LootCollector.TryCollectLoot(expLoot, 100, out int consumed);

            Assert.IsTrue(collected);
            Assert.AreEqual(100, consumed);
            Assert.AreEqual(100, rig.WalletAndExp.Experience);
            Assert.AreEqual(0, rig.Inventory.Controller.Model.GetUsedSlotCount());
        }
    }
}
```

## `Tests/EditMode/ItemTestFixtureBuilder.cs`

```csharp
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TheLastSasak.Items.Artifact;
using TheLastSasak.Items.Catalog;
using TheLastSasak.Items.Definitions;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Inventory;
using TheLastSasak.Items.Loot;
using TheLastSasak.Items.Modifiers;
using TheLastSasak.Player.Stats;
using TheLastSasak.Systems.Save;
using PlayerInventory = TheLastSasak.Items.Inventory.Inventory;

namespace TheLastSasak.Tests.EditMode
{
    public sealed class TestMaterialItemSO : ItemDefinitionSO
    {
        public void Configure(string id, string title, int maxStack)
        {
            ItemTestFixtureBuilder.SetPrivateField(this, "itemId", id);
            ItemTestFixtureBuilder.SetPrivateField(this, "displayName", title);
            SetCategory(ItemCategory.Material);
            SetMaxStackSize(maxStack);
        }
    }

    public sealed class TestActionGate : MonoBehaviour, IWeaponSwitchGate
    {
        public bool AllowSwitch = true;
        public bool AllowChange = true;

        public bool CanSwitchWeapon() => AllowSwitch;
        public bool CanChangeEquipment() => AllowChange;
    }

    public sealed class TestCombatReceiver : MonoBehaviour, IWeaponCombatReceiver
    {
        public WeaponDefinitionSO ActiveLoadout { get; private set; }
        public int SetLoadoutCallCount { get; private set; }
        public int ClearLoadoutCallCount { get; private set; }

        public void SetWeaponLoadout(WeaponDefinitionSO weapon)
        {
            ActiveLoadout = weapon;
            SetLoadoutCallCount++;
        }

        public void ClearWeaponLoadout()
        {
            ActiveLoadout = null;
            ClearLoadoutCallCount++;
        }
    }

    public sealed class TestHealthReceiver : MonoBehaviour, IHealthStatReceiver
    {
        public float CurrentHealth = 50f;
        public float MaxHealth = 100f;

        public void ApplyMaxHealthChange(float previousMaxHealth, float newMaxHealth, MaxHealthRecalculationPolicy policy)
        {
            CurrentHealth = HealthPolicyUtility.ResolveNewCurrentHealth(
                CurrentHealth, previousMaxHealth, newMaxHealth, policy);
            MaxHealth = newMaxHealth;
        }
    }

    public sealed class TestWalletAndExp : MonoBehaviour, ICurrencyReceiver, IExperienceReceiver
    {
        public int Souls { get; private set; }
        public int Experience { get; private set; }

        public void AddCurrency(int amount) => Souls += amount;
        public void AddExperience(int amount) => Experience += amount;
    }

    public sealed class ItemTestFixtureBuilder
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private readonly List<string> _createdFiles = new List<string>();

        public T Track<T>(T obj) where T : Object
        {
            if (obj != null) _createdObjects.Add(obj);
            return obj;
        }

        public void TrackFile(string path)
        {
            if (!string.IsNullOrEmpty(path)) _createdFiles.Add(path);
        }

        public static void SetPrivateField(Object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Public);

            if (field == null && target.GetType().BaseType != null)
            {
                field = target.GetType().BaseType.GetField(
                    fieldName,
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public);
            }

            if (field == null && target.GetType().BaseType?.BaseType != null)
            {
                field = target.GetType().BaseType.BaseType.GetField(
                    fieldName,
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public);
            }

            field?.SetValue(target, value);
        }

        public TestMaterialItemSO CreateMaterial(string id, string title, int maxStack = 10)
        {
            var mat = Track(ScriptableObject.CreateInstance<TestMaterialItemSO>());
            mat.name = id;
            mat.Configure(id, title, maxStack);
            return mat;
        }

        public WeaponDefinitionSO CreateWeapon(
            string id,
            string title,
            string visualId,
            AttackDefinitionSO[] comboChain = null,
            AnimatorOverrideController overrideCtrl = null,
            params StatModifier[] modifiers)
        {
            var weapon = Track(ScriptableObject.CreateInstance<WeaponDefinitionSO>());
            weapon.name = id;
            SetPrivateField(weapon, "itemId", id);
            SetPrivateField(weapon, "displayName", title);
            SetPrivateField(weapon, "category", ItemCategory.Weapon);
            SetPrivateField(weapon, "maxStackSize", 1);
            SetPrivateField(weapon, "weaponVisualId", visualId);
            SetPrivateField(weapon, "animatorOverride", overrideCtrl);

            if (comboChain == null)
            {
                var atk1 = Track(ScriptableObject.CreateInstance<AttackDefinitionSO>());
                var atk2 = Track(ScriptableObject.CreateInstance<AttackDefinitionSO>());
                comboChain = new[] { atk1, atk2 };
            }
            SetPrivateField(weapon, "comboChain", comboChain);
            SetPrivateField(weapon, "baseModifiers", new List<StatModifier>(modifiers));
            return weapon;
        }

        public ArmorDefinitionSO CreateArmor(
            string id,
            string title,
            Material material = null,
            string visualId = "",
            params StatModifier[] modifiers)
        {
            var armor = Track(ScriptableObject.CreateInstance<ArmorDefinitionSO>());
            armor.name = id;
            SetPrivateField(armor, "itemId", id);
            SetPrivateField(armor, "displayName", title);
            SetPrivateField(armor, "category", ItemCategory.Armor);
            SetPrivateField(armor, "maxStackSize", 1);
            SetPrivateField(armor, "armorMaterial", material);
            SetPrivateField(armor, "armorVisualId", visualId);
            SetPrivateField(armor, "statModifiers", new List<StatModifier>(modifiers));
            return armor;
        }

        public ArtifactDefinitionSO CreateArtifact(
            string id,
            string title,
            params StatModifier[] modifiers)
        {
            var artifact = Track(ScriptableObject.CreateInstance<ArtifactDefinitionSO>());
            artifact.name = id;
            SetPrivateField(artifact, "itemId", id);
            SetPrivateField(artifact, "displayName", title);
            SetPrivateField(artifact, "category", ItemCategory.Artifact);
            SetPrivateField(artifact, "maxStackSize", 1);
            SetPrivateField(artifact, "statModifiers", new List<StatModifier>(modifiers));
            return artifact;
        }

        public ItemCatalogSO CreateCatalog(params ItemDefinitionSO[] items)
        {
            var catalog = Track(ScriptableObject.CreateInstance<ItemCatalogSO>());
            SetPrivateField(catalog, "items", new List<ItemDefinitionSO>(items));
            catalog.RebuildCache();
            return catalog;
        }

        public LootDefinitionSO CreateLoot(
            string lootId,
            LootRewardType rewardType,
            ItemDefinitionSO itemDef = null,
            int amount = 1,
            LootPickup pickupPrefab = null)
        {
            var loot = Track(ScriptableObject.CreateInstance<LootDefinitionSO>());
            SetPrivateField(loot, "lootId", lootId);
            SetPrivateField(loot, "rewardType", rewardType);
            SetPrivateField(loot, "itemDefinition", itemDef);
            SetPrivateField(loot, "amount", amount);
            SetPrivateField(loot, "pickupPrefab", pickupPrefab);
            return loot;
        }

        public PlayerBaseStatsSO CreateBaseStats(float maxHp = 100f, float damage = 25f, float attackSpeed = 1f)
        {
            var stats = Track(ScriptableObject.CreateInstance<PlayerBaseStatsSO>());
            SetPrivateField(stats, "maxHealth", maxHp);
            SetPrivateField(stats, "attackDamage", damage);
            SetPrivateField(stats, "attackSpeed", attackSpeed);
            return stats;
        }

        public PlayerRig CreatePlayerRig(PlayerBaseStatsSO baseStats = null)
        {
            var root = Track(new GameObject("TestPlayer"));
            var actionGate = root.AddComponent<TestActionGate>();
            var combatReceiver = root.AddComponent<TestCombatReceiver>();
            var healthReceiver = root.AddComponent<TestHealthReceiver>();
            var walletAndExp = root.AddComponent<TestWalletAndExp>();
            var animator = root.AddComponent<Animator>();

            var inventory = root.AddComponent<PlayerInventory>();
            var equipment = root.AddComponent<EquipmentController>();
            SetPrivateField(equipment, "allowEquipWithoutInventoryInEditor", false);
            equipment.SetActionGate(actionGate);
            equipment.SetOwnershipQuery(inventory);

            var artifact = root.AddComponent<ArtifactController>();
            SetPrivateField(artifact, "allowEquipWithoutInventoryInEditor", false);
            artifact.SetActionGate(actionGate);
            artifact.SetOwnershipQuery(inventory);

            var txHandler = root.AddComponent<EquipmentTransactionHandler>();
            SetPrivateField(txHandler, "inventory", inventory);
            SetPrivateField(txHandler, "equipmentController", equipment);

            // Scene-authored sockets
            var slot1Root = Track(new GameObject("WeaponSlot_01"));
            slot1Root.transform.SetParent(root.transform);
            var klewangVis1 = Track(new GameObject("KlewangVisual"));
            klewangVis1.transform.SetParent(slot1Root.transform);

            var slot2Root = Track(new GameObject("WeaponSlot_02"));
            slot2Root.transform.SetParent(root.transform);
            var pedangVis2 = Track(new GameObject("PedangCepatVisual"));
            pedangVis2.transform.SetParent(slot2Root.transform);

            var armorObj = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            armorObj.name = "ArmorVisual";
            armorObj.transform.SetParent(root.transform);
            var armorRenderer = armorObj.GetComponent<Renderer>();

            var visualCtrl = root.AddComponent<EquipmentVisualController>();
            SetPrivateField(visualCtrl, "equipmentController", equipment);
            SetPrivateField(visualCtrl, "weaponSlot01Root", slot1Root);
            SetPrivateField(visualCtrl, "weaponSlot02Root", slot2Root);
            SetPrivateField(visualCtrl, "slot01Visuals", new List<EquipmentVisualController.VisualEntry>
            {
                new EquipmentVisualController.VisualEntry { visualId = "KlewangVisual", visualObject = klewangVis1 }
            });
            SetPrivateField(visualCtrl, "slot02Visuals", new List<EquipmentVisualController.VisualEntry>
            {
                new EquipmentVisualController.VisualEntry { visualId = "PedangCepatVisual", visualObject = pedangVis2 }
            });
            SetPrivateField(visualCtrl, "armorRenderers", new[] { armorRenderer });

            var combatAdapter = root.AddComponent<WeaponCombatAdapter>();
            SetPrivateField(combatAdapter, "equipmentController", equipment);
            SetPrivateField(combatAdapter, "playerAnimator", animator);
            SetPrivateField(combatAdapter, "combatReceiverComponent", combatReceiver);

            var statCtrl = root.AddComponent<PlayerStatController>();
            if (baseStats != null)
            {
                SetPrivateField(statCtrl, "baseStatsAsset", baseStats);
            }
            SetPrivateField(statCtrl, "equipmentController", equipment);
            SetPrivateField(statCtrl, "artifactController", artifact);

            var lootCollector = root.AddComponent<LootCollector>();
            SetPrivateField(lootCollector, "inventory", inventory);
            lootCollector.SetCurrencyReceiver(walletAndExp);
            lootCollector.SetExperienceReceiver(walletAndExp);

            // Aktifkan subscription OnEnable
            visualCtrl.enabled = false;
            visualCtrl.enabled = true;
            combatAdapter.enabled = false;
            combatAdapter.enabled = true;
            statCtrl.enabled = false;
            statCtrl.enabled = true;

            return new PlayerRig
            {
                Root = root,
                ActionGate = actionGate,
                CombatReceiver = combatReceiver,
                HealthReceiver = healthReceiver,
                WalletAndExp = walletAndExp,
                Animator = animator,
                Inventory = inventory,
                Equipment = equipment,
                Artifact = artifact,
                TransactionHandler = txHandler,
                VisualController = visualCtrl,
                CombatAdapter = combatAdapter,
                StatController = statCtrl,
                LootCollector = lootCollector,
                WeaponSlot01Root = slot1Root,
                WeaponSlot02Root = slot2Root,
                ArmorRenderer = armorRenderer
            };
        }

        public void Dispose()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            for (int i = 0; i < _createdFiles.Count; i++)
            {
                if (File.Exists(_createdFiles[i]))
                {
                    File.Delete(_createdFiles[i]);
                }
            }
            _createdFiles.Clear();
        }
    }

    public struct PlayerRig
    {
        public GameObject Root;
        public TestActionGate ActionGate;
        public TestCombatReceiver CombatReceiver;
        public TestHealthReceiver HealthReceiver;
        public TestWalletAndExp WalletAndExp;
        public Animator Animator;
        public PlayerInventory Inventory;
        public EquipmentController Equipment;
        public ArtifactController Artifact;
        public EquipmentTransactionHandler TransactionHandler;
        public EquipmentVisualController VisualController;
        public WeaponCombatAdapter CombatAdapter;
        public PlayerStatController StatController;
        public LootCollector LootCollector;
        public GameObject WeaponSlot01Root;
        public GameObject WeaponSlot02Root;
        public Renderer ArmorRenderer;
    }
}
```

## `Tests/EditMode/LootAndPersistenceDomainTests.cs`

```csharp
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TheLastSasak.Items.Equipment;
using TheLastSasak.Items.Loot;
using TheLastSasak.Items.Modifiers;
using TheLastSasak.Systems.Save;

namespace TheLastSasak.Tests.EditMode
{
    [TestFixture]
    public class LootAndPersistenceDomainTests
    {
        private ItemTestFixtureBuilder _builder;

        [SetUp]
        public void SetUp()
        {
            _builder = new ItemTestFixtureBuilder();
        }

        [TearDown]
        public void TearDown()
        {
            _builder.Dispose();
        }

        [Test]
        public void L01_ItemPickup_AddsItemToInventoryAndMarksCollected()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var lootDef = _builder.CreateLoot("loot.klewang", LootRewardType.Item, klewang, 1);

            var pickupObj = _builder.Track(new GameObject("Pickup_Klewang"));
            var pickup = pickupObj.AddComponent<LootPickup>();
            pickup.Initialize(lootDef, 1, null, null);

            bool success = pickup.TryCollectBy(rig.LootCollector);

            Assert.IsTrue(success);
            Assert.IsTrue(pickup.IsCollected);
            Assert.IsFalse(pickupObj.activeSelf);
            Assert.IsTrue(rig.Inventory.HasItem(klewang));
        }

        [Test]
        public void L02_FullInventoryPickup_PreservesWorldPickupWithoutLoss()
        {
            var rig = _builder.CreatePlayerRig();
            ItemTestFixtureBuilder.SetPrivateField(rig.Inventory, "capacity", 1);

            var matA = _builder.CreateMaterial("material.a", "Mat A", maxStack: 1);
            var matB = _builder.CreateMaterial("material.b", "Mat B", maxStack: 1);
            rig.Inventory.TryAddItem(matA, 1);

            var lootDefB = _builder.CreateLoot("loot.mat_b", LootRewardType.Item, matB, 1);
            var pickupObj = _builder.Track(new GameObject("Pickup_MatB"));
            var pickup = pickupObj.AddComponent<LootPickup>();
            pickup.Initialize(lootDefB, 1, null, null);

            bool collected = pickup.TryCollectBy(rig.LootCollector);

            Assert.IsFalse(collected);
            Assert.IsFalse(pickup.IsCollected);
            Assert.IsTrue(pickupObj.activeSelf);
            Assert.AreEqual(1, pickup.RemainingAmount);
        }

        [Test]
        public void L03_CurrencyPickup_AddsSoulsToWallet()
        {
            var rig = _builder.CreatePlayerRig();
            var soulsLoot = _builder.CreateLoot("loot.souls", LootRewardType.Currency, amount: 75);

            var pickupObj = _builder.Track(new GameObject("Pickup_Souls"));
            var pickup = pickupObj.AddComponent<LootPickup>();
            pickup.Initialize(soulsLoot, 75, null, null);

            Assert.IsTrue(pickup.TryCollectBy(rig.LootCollector));
            Assert.AreEqual(75, rig.WalletAndExp.Souls);
            Assert.AreEqual(0, rig.Inventory.Controller.Model.GetUsedSlotCount());
        }

        [Test]
        public void L04_ExpPickup_AddsExperienceToExperienceSystem()
        {
            var rig = _builder.CreatePlayerRig();
            var expLoot = _builder.CreateLoot("loot.exp", LootRewardType.Experience, amount: 120);

            var pickupObj = _builder.Track(new GameObject("Pickup_Exp"));
            var pickup = pickupObj.AddComponent<LootPickup>();
            pickup.Initialize(expLoot, 120, null, null);

            Assert.IsTrue(pickup.TryCollectBy(rig.LootCollector));
            Assert.AreEqual(120, rig.WalletAndExp.Experience);
            Assert.AreEqual(0, rig.Inventory.Controller.Model.GetUsedSlotCount());
        }

        [Test]
        public void L05_RepeatedPickupAndRewardCollector_PreventsDoubleRewards()
        {
            var rig = _builder.CreatePlayerRig();
            var soulsLoot = _builder.CreateLoot("loot.souls", LootRewardType.Currency, amount: 50);

            var pickupObj = _builder.Track(new GameObject("Pickup_Souls"));
            var pickup = pickupObj.AddComponent<LootPickup>();
            pickup.Initialize(soulsLoot, 50, null, null);

            Assert.IsTrue(pickup.TryCollectBy(rig.LootCollector));
            Assert.IsFalse(pickup.TryCollectBy(rig.LootCollector));
            Assert.AreEqual(50, rig.WalletAndExp.Souls);

            // Uji anti double-reward pada RewardCollector musuh
            var enemyObj = _builder.Track(new GameObject("Enemy"));
            var rewardCollector = enemyObj.AddComponent<RewardCollector>();
            ItemTestFixtureBuilder.SetPrivateField(rewardCollector, "directSoulsReward", 30);
            ItemTestFixtureBuilder.SetPrivateField(rewardCollector, "directExperienceReward", 40);

            rewardCollector.DistributeRewards(rig.Root);
            rewardCollector.DistributeRewards(rig.Root);

            Assert.AreEqual(80, rig.WalletAndExp.Souls);
            Assert.AreEqual(40, rig.WalletAndExp.Experience);
        }

        [Test]
        public void L06_PooledPickup_ResetsStateCleanlyOnReuse()
        {
            var rig = _builder.CreatePlayerRig();
            var shard = _builder.CreateMaterial("material.serpihan_roh", "Serpihan Roh", maxStack: 10);

            var prefabObj = _builder.Track(new GameObject("Pickup_Prefab"));
            prefabObj.SetActive(false);
            var prefabPickup = prefabObj.AddComponent<LootPickup>();

            var lootDef = _builder.CreateLoot("loot.shard", LootRewardType.Item, shard, 2, prefabPickup);

            var dropCtrlObj = _builder.Track(new GameObject("LootDropController"));
            var dropCtrl = dropCtrlObj.AddComponent<LootDropController>();

            // Siklus 1: Spawn 2, ambil semua, kembali ke pool
            LootPickup instance1 = dropCtrl.SpawnLoot(lootDef, Vector3.zero, 2);
            Assert.IsTrue(instance1.TryCollectBy(rig.LootCollector));
            Assert.IsFalse(instance1.gameObject.activeSelf);

            // Siklus 2: Spawn ulang 5 dari pool yang sama
            LootPickup instance2 = dropCtrl.SpawnLoot(lootDef, Vector3.one, 5);
            Assert.AreSame(instance1, instance2);
            Assert.IsFalse(instance2.IsCollected);
            Assert.AreEqual(5, instance2.RemainingAmount);
            Assert.IsTrue(instance2.TryCollectBy(rig.LootCollector));
            Assert.AreEqual(7, rig.Inventory.GetItemCount(shard));
        }

        [Test]
        public void P01_And_P02_SaveAndLoadInventory_RestoresAllItemsAndSlotIndices()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var shard = _builder.CreateMaterial("material.serpihan_roh", "Serpihan Roh", maxStack: 10);
            var catalog = _builder.CreateCatalog(klewang, shard);

            var saveSystem = CreateTestSaveSystem(rig, catalog, "tls_test_p01.json");

            rig.Inventory.TryAddItem(klewang, 1);
            rig.Inventory.TryAddItem(shard, 4);

            Assert.IsTrue(saveSystem.SaveGame());

            // Bersihkan inventory lalu muat ulang dari JSON
            rig.Inventory.Controller.ClearInventory();
            Assert.AreEqual(0, rig.Inventory.Controller.Model.GetUsedSlotCount());

            Assert.IsTrue(saveSystem.LoadGame());
            Assert.IsTrue(rig.Inventory.HasItem(klewang));
            Assert.AreEqual(4, rig.Inventory.GetItemCount(shard));
            Assert.AreEqual(klewang, rig.Inventory.GetSlots()[0].ItemDefinition);
            Assert.AreEqual(shard, rig.Inventory.GetSlots()[1].ItemDefinition);
        }

        [Test]
        public void P03_And_P04_SaveAndLoadEquipment_RestoresSlotsVisualsAndRecalculatedStats()
        {
            var baseStats = _builder.CreateBaseStats(maxHp: 100f, damage: 25f);
            var rig = _builder.CreatePlayerRig(baseStats);

            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var pedang = _builder.CreateWeapon(
                "weapon.pedang_cepat", "Pedang Cepat", "PedangCepatVisual",
                modifiers: new StatModifier(StatType.AttackDamage, ModifierOperation.Additive, 15f));
            var armor = _builder.CreateArmor(
                "armor.besi_ambat", "Besi Ambat",
                modifiers: new StatModifier(StatType.MaxHealth, ModifierOperation.Additive, 20f));
            var artifact = _builder.CreateArtifact(
                "artifact.batu_ambang", "Batu Ambang",
                new StatModifier(StatType.MaxHealth, ModifierOperation.Additive, 25f));

            var catalog = _builder.CreateCatalog(klewang, pedang, armor, artifact);
            var saveSystem = CreateTestSaveSystem(rig, catalog, "tls_test_p03.json");

            rig.Inventory.TryAddItem(klewang);
            rig.Inventory.TryAddItem(pedang);
            rig.Inventory.TryAddItem(armor);
            rig.Inventory.TryAddItem(artifact);

            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot1, klewang);
            rig.Equipment.TryEquipWeapon(WeaponSlotType.Slot2, pedang);
            rig.Equipment.TrySwitchWeaponSlot(WeaponSlotType.Slot2);
            rig.Equipment.TryEquipArmor(armor);
            rig.Artifact.TryEquipArtifact(0, artifact);

            Assert.IsTrue(saveSystem.SaveGame());

            // Reset seluruh state runtime sebelum load
            rig.Equipment.RestoreEquipmentState(null, null, WeaponSlotType.None, null);
            rig.Artifact.RestoreArtifactState(null);
            rig.Inventory.Controller.ClearInventory();

            Assert.IsTrue(saveSystem.LoadGame());

            Assert.AreEqual(klewang, rig.Equipment.State.WeaponSlot1);
            Assert.AreEqual(pedang, rig.Equipment.State.WeaponSlot2);
            Assert.AreEqual(WeaponSlotType.Slot2, rig.Equipment.ActiveWeaponSlot);
            Assert.AreEqual(armor, rig.Equipment.EquippedArmor);
            Assert.AreEqual(artifact, rig.Artifact.GetArtifactInSlot(0));
            Assert.IsTrue(rig.WeaponSlot02Root.activeSelf);
            Assert.AreEqual(40f, rig.StatController.FinalAttackDamage, 0.001f);
            Assert.AreEqual(145f, rig.StatController.FinalMaxHealth, 0.001f);
        }

        [Test]
        public void P05_InvalidItemId_SafelyDiscardedWithWarningDuringLoad()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var catalog = _builder.CreateCatalog(klewang);
            var saveSystem = CreateTestSaveSystem(rig, catalog, "tls_test_p05.json");

            var corruptedData = new TLS_SaveData();
            corruptedData.InventorySaveData.Items.Add(new InventorySlotSaveEntry(0, "weapon.klewang", 1));
            corruptedData.InventorySaveData.Items.Add(new InventorySlotSaveEntry(1, "weapon.id_tidak_valid", 1));
            corruptedData.EquipmentSaveData.WeaponSlot1Id = "weapon.klewang";
            corruptedData.EquipmentSaveData.WeaponSlot2Id = "weapon.id_tidak_valid";
            corruptedData.EquipmentSaveData.ActiveWeaponSlot = 1;

            File.WriteAllText(saveSystem.SaveFilePath, JsonUtility.ToJson(corruptedData, true));

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("tidak ditemukan di catalog"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("tidak valid atau tidak ada di catalog"));

            Assert.IsTrue(saveSystem.LoadGame());
            Assert.IsTrue(rig.Inventory.HasItem(klewang));
            Assert.AreEqual(1, rig.Inventory.Controller.Model.GetUsedSlotCount());
            Assert.IsNull(rig.Equipment.State.WeaponSlot2);
        }

        [Test]
        public void P06_VersionMigration_MigratesV0SaveAndNormalizesIds()
        {
            var rig = _builder.CreatePlayerRig();
            var klewang = _builder.CreateWeapon("weapon.klewang", "Klewang", "KlewangVisual");
            var catalog = _builder.CreateCatalog(klewang);
            var saveSystem = CreateTestSaveSystem(rig, catalog, "tls_test_p06.json");

            var legacyV0 = new TLS_SaveData
            {
                SaveVersion = 0
            };
            legacyV0.InventorySaveData.Items.Add(new InventorySlotSaveEntry(0, "  WEAPON.KLEWANG  ", 1));
            legacyV0.EquipmentSaveData.WeaponSlot1Id = "  WEAPON.KLEWANG ";
            legacyV0.EquipmentSaveData.ActiveWeaponSlot = 1;

            File.WriteAllText(saveSystem.SaveFilePath, JsonUtility.ToJson(legacyV0, true));

            Assert.IsTrue(saveSystem.LoadGame());
            Assert.AreEqual(TLS_SaveData.LatestSaveVersion, saveSystem.CurrentSaveData.SaveVersion);
            Assert.IsTrue(rig.Inventory.HasItem(klewang));
            Assert.AreEqual(klewang, rig.Equipment.ActiveWeapon);
        }

        private SaveSystem CreateTestSaveSystem(PlayerRig rig, TheLastSasak.Items.Catalog.ItemCatalogSO catalog, string fileName)
        {
            var coordinator = rig.Root.AddComponent<ItemPersistenceCoordinator>();
            ItemTestFixtureBuilder.SetPrivateField(coordinator, "itemCatalog", catalog);
            ItemTestFixtureBuilder.SetPrivateField(coordinator, "inventory", rig.Inventory);
            ItemTestFixtureBuilder.SetPrivateField(coordinator, "equipmentController", rig.Equipment);
            ItemTestFixtureBuilder.SetPrivateField(coordinator, "artifactController", rig.Artifact);
            ItemTestFixtureBuilder.SetPrivateField(coordinator, "playerStatController", rig.StatController);

            var saveObj = _builder.Track(new GameObject("TestSaveSystem"));
            var saveSystem = saveObj.AddComponent<SaveSystem>();
            ItemTestFixtureBuilder.SetPrivateField(saveSystem, "saveFileName", fileName);
            ItemTestFixtureBuilder.SetPrivateField(saveSystem, "itemPersistence", coordinator);

            _builder.TrackFile(saveSystem.SaveFilePath);
            return saveSystem;
        }
    }
}
```
