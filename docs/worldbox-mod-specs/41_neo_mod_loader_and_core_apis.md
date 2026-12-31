# 41. `NeoModLoader` 主要公開 API・`AssetManager` 静的ライブラリ索引

`NeoModLoader` 配下（`api/`・`ui/`・`services/`・`utils/`・`constants/`）の公開型・メソッドシグネチャ、および `AssetManager` 全静的フィールドを直接抽出。

## 1. `AssetManager` 全 129 静的ライブラリフィールド

| ライブラリ型 | フィールド名 |
|---|---|
| `TileEffectsLibrary` | `tile_tile_effects` |
| `KingdomBannerLibrary` | `kingdom_banners_library` |
| `CultureBannerLibrary` | `culture_banners_library` |
| `ClanBannerLibrary` | `clan_banners_library` |
| `ReligionBannerLibrary` | `religion_banners_library` |
| `LanguageBannerLibrary` | `language_banners_library` |
| `SubspeciesBannerLibrary` | `subspecies_banners_library` |
| `FamilysBannerLibrary` | `family_banners_library` |
| `WorldTimeScaleLibrary` | `time_scales` |
| `OptionsLibrary` | `options_library` |
| `WorldLawLibrary` | `world_laws_library` |
| `WorldLawGroupLibrary` | `world_law_groups` |
| `OnomasticsLibrary` | `onomastics_library` |
| `OnomasticsEvolutionLibrary` | `onomastics_evolution_library` |
| `LinguisticsLibrary` | `linguistics_library` |
| `WordsLibrary` | `words_library` |
| `SentencesLibrary` | `sentences_library` |
| `StoryLibrary` | `story_library` |
| `RarityLibrary` | `rarity_library` |
| `GraphTimeLibrary` | `graph_time_library` |
| `HistoryDataLibrary` | `history_data_library` |
| `HistoryMetaDataLibrary` | `history_meta_data_library` |
| `BaseStatsLibrary` | `base_stats_library` |
| `ChromosomeTypeLibrary` | `chromosome_type_library` |
| `GeneLibrary` | `gene_library` |
| `NameplateLibrary` | `nameplates_library` |
| `MetaTypeLibrary` | `meta_type_library` |
| `MetaCustomizationLibrary` | `meta_customization_library` |
| `MetaRepresentationLibrary` | `meta_representation_library` |
| `DecisionsLibrary` | `decisions_library` |
| `NeuralLayerLibrary` | `neural_layers` |
| `LoyaltyLibrary` | `loyalty_library` |
| `OpinionLibrary` | `opinion_library` |
| `HappinessLibrary` | `happiness_library` |
| `KingdomJobLibrary` | `job_kingdom` |
| `BehaviourTaskKingdomLibrary` | `tasks_kingdom` |
| `WorldLogLibrary` | `world_log_library` |
| `HistoryGroupLibrary` | `history_groups` |
| `CityJobLibrary` | `job_city` |
| `BehaviourTaskCityLibrary` | `tasks_city` |
| `ActorJobLibrary` | `job_actor` |
| `BehaviourTaskActorLibrary` | `tasks_actor` |
| `CitizenJobLibrary` | `citizen_job_library` |
| `CultureTraitLibrary` | `culture_traits` |
| `CultureTraitGroupLibrary` | `culture_trait_groups` |
| `LanguageTraitLibrary` | `language_traits` |
| `LanguageTraitGroupLibrary` | `language_trait_groups` |
| `SubspeciesTraitLibrary` | `subspecies_traits` |
| `SubspeciesTraitGroupLibrary` | `subspecies_trait_groups` |
| `ClanTraitLibrary` | `clan_traits` |
| `ClanTraitGroupLibrary` | `clan_trait_groups` |
| `ReligionTraitLibrary` | `religion_traits` |
| `ReligionTraitGroupLibrary` | `religion_trait_groups` |
| `TraitRainLibrary` | `trait_rains` |
| `CommunicationLibrary` | `communication_library` |
| `CommunicationTopicLibrary` | `communication_topic_library` |
| `BookTypeLibrary` | `book_types` |
| `PersonalityLibrary` | `personalities` |
| `ProfessionLibrary` | `professions` |
| `DropsLibrary` | `drops` |
| `BuildingLibrary` | `buildings` |
| `ActorAssetLibrary` | `actor_library` |
| `ActorTraitLibrary` | `traits` |
| `ActorTraitGroupLibrary` | `trait_groups` |
| `KingdomLibrary` | `kingdoms` |
| `KingdomTraitLibrary` | `kingdoms_traits` |
| `KingdomTraitGroupLibrary` | `kingdoms_traits_groups` |
| `NameGeneratorLibrary` | `name_generator` |
| `NameSetsLibrary` | `name_sets` |
| `DisasterLibrary` | `disasters` |
| `PhenotypeLibrary` | `phenotype_library` |
| `BiomeLibrary` | `biome_library` |
| `ResourceLibrary` | `resources` |
| `ItemLibrary` | `items` |
| `ItemModifierLibrary` | `items_modifiers` |
| `ItemGroupLibrary` | `item_groups` |
| `UnitHandToolLibrary` | `unit_hand_tools` |
| `ProjectileLibrary` | `projectiles` |
| `BuildOrderLibrary` | `city_build_orders` |
| `ArchitectureLibrary` | `architecture_library` |
| `CloudLibrary` | `clouds` |
| `MonthLibrary` | `months` |
| `TileLibrary` | `tiles` |
| `TopTileLibrary` | `top_tiles` |
| `TerraformLibrary` | `terraform` |
| `PowerLibrary` | `powers` |
| `SpellLibrary` | `spells` |
| `StatusLibrary` | `status` |
| `TesterJobLibrary` | `tester_jobs` |
| `TesterBehTaskLibrary` | `tester_tasks` |
| `MusicBoxLibrary` | `music_box` |
| `AchievementLibrary` | `achievements` |
| `AchievementGroupLibrary` | `achievement_groups` |
| `SignalLibrary` | `signals` |
| `MapGenSettingsLibrary` | `map_gen_settings` |
| `MapGenTemplateLibrary` | `map_gen_templates` |
| `QuantumSpriteLibrary` | `quantum_sprites` |
| `WorldBehaviourLibrary` | `world_behaviours` |
| `MapSizeLibrary` | `map_sizes` |
| `WorldAgeLibrary` | `era_library` |
| `EffectsLibrary` | `effects_library` |
| `SimGlobals` | `sim_globals_library` |
| `ColorStyleLibrary` | `color_style_library` |
| `ClanColorsLibrary` | `clan_colors_library` |
| `SubspeciesColorsLibrary` | `subspecies_colors_library` |
| `FamiliesColorsLibrary` | `families_colors_library` |
| `ArmiesColorsLibrary` | `armies_colors_library` |
| `LanguagesColorsLibrary` | `languages_colors_library` |
| `KingdomColorsLibrary` | `kingdom_colors_library` |
| `CultureColorsLibrary` | `culture_colors_library` |
| `ReligionColorsLibrary` | `religion_colors_library` |
| `ArchitectMoodLibrary` | `architect_mood_library` |
| `PlotsLibrary` | `plots_library` |
| `PlotCategoryLibrary` | `plot_category_library` |
| `TooltipLibrary` | `tooltips` |
| `WarTypeLibrary` | `war_types_library` |
| `HotkeyLibrary` | `hotkey_library` |
| `StatisticsLibrary` | `statistics_library` |
| `BrushLibrary` | `brush_library` |
| `DebugToolLibrary` | `debug_tool_library` |
| `CombatActionLibrary` | `combat_action_library` |
| `DynamicSpritesLibrary` | `dynamic_sprites_library` |
| `KnowledgeLibrary` | `knowledge_library` |
| `WindowLibrary` | `window_library` |
| `MetaTextReportLibrary` | `meta_text_report_library` |
| `ListWindowLibrary` | `list_window_library` |
| `PowerTabLibrary` | `power_tab_library` |
| `LocaleGroupLibrary` | `locale_groups_library` |
| `GameLanguageLibrary` | `game_language_library` |

## 2. `NeoModLoader` 主要公開 API（抜粋 92 ファイル / `NeoModLoader` 全 `.cs` 216 ファイル）

### `NeoModLoader.api/AbstractListWindow.cs` — `AbstractListWindow`

### `NeoModLoader.api/AbstractListWindowItem.cs` — `AbstractListWindowItem`
- `void Setup(TItem pObject)`

### `NeoModLoader.api/AbstractWideWindow.cs` — `AbstractWideWindow`
- `void SetSize(Vector2 pSize)`
- `T CreateAndInit(string pWindowId, Vector2 pSize = default(Vector2)`

### `NeoModLoader.api/AbstractWindow.cs` — `AbstractWindow`
- `T CreateAndInit(string pWindowId)`
- `void OnNormalDisable()`
- `void OnFirstEnable()`
- `void OnNormalEnable()`

### `NeoModLoader.api/AttachedModComponent.cs` — `AttachedModComponent`
- `ModDeclare GetDeclaration()`
- `GameObject GetGameObject()`
- `string GetUrl()`
- `void OnLoad(ModDeclare pModDecl, GameObject pGameObject)`

### `NeoModLoader.api/BasicMod.cs` — `BasicMod`
- `ModConfig GetConfig()`
- `string GetLocaleFilesDirectory(ModDeclare pModDeclare)`
- `GameObject GetGameObject()`
- `string GetUrl()`
- `void OnLoad(ModDeclare pModDecl, GameObject pGameObject)`
- `void Init()`
- `void PostInit()`
- `ModDeclare GetDeclaration()`
- `GameObject NewPrefab(string name)`
- `void LogInfo(string message)`
- `void LogWarning(string message)`
- `void LogError(string message)`

### `NeoModLoader.api/BepinexMod.cs` — `BepinexMod`
- `MonoBehaviour GetModComponent()`
- `void OnLoad(ModDeclare pModDecl, MonoBehaviour pModComponent)`

### `NeoModLoader.api/ConfigItemType.cs` — `ConfigItemType`

### `NeoModLoader.api/FeatureLoadException.cs` — `FeatureLoadException`

### `NeoModLoader.api/IConfigurable.cs` — `IConfigurable`

### `NeoModLoader.api/ICsvSepCustomized.cs` — `ICsvSepCustomized`

### `NeoModLoader.api/IDecoratePanel.cs` — `IDecoratePanel`

### `NeoModLoader.api/IFeatureLoadManaged.cs` — `IFeatureLoadManaged`

### `NeoModLoader.api/ILocalizable.cs` — `ILocalizable`

### `NeoModLoader.api/IMod.cs` — `IMod`

### `NeoModLoader.api/IModFeature.cs` — `IModFeature`

### `NeoModLoader.api/IModFeatureManager.cs` — `IModFeatureManager`

### `NeoModLoader.api/IReloadable.cs` — `IReloadable`

### `NeoModLoader.api/IStagedLoad.cs` — `IStagedLoad`

### `NeoModLoader.api/IUnloadable.cs` — `IUnloadable`

### `NeoModLoader.api/ModConfig.cs` — `ModConfig`
- `void MergeWith(ModConfig pDefaultConfig)`
- `void ApplyCallbacks()`
- `void Save(string path = null)`
- `void CreateGroup(string pId)`
- `ModConfigItem AddConfigItem(string pGroupId, string pId, ConfigItemType pType, object pDefaultValue, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSliderItemWithRange(string pGroupId, string pId, float pDefaultValue, float pMinValue, float pMaxValue, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSliderItemWithIntRange(string pGroupId, string pId, int pDefaultValue, int pMinValue, int pMaxValue, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSelectItem(string pGroupId, string pId, int pDefaultIndex, int pOptionCount, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- `ModConfigItem AddConfigSelectItem(string pGroupId, string pId, int pDefaultIndex, IEnumerable<string> pOptions, string pIconPath = "", string pCallback = "", bool pSkipCallback = false)`
- *(※ 内部ネストクラス `ConfigItemMeta<T>` / `ConfigStateEntry<T>` が `CreateDefaultState()`, `NormalizeState(ConfigStateEntry)`, `ApplyMeta(ModConfigItem)` を実装)*

### `NeoModLoader.api/ModConfigItem.cs` — `ModConfigItem`
- `void SetFloatRange(float pMin, float pMax)`
- `void SetIntRange(int pMin, int pMax)`
- `void SetValue(object val, bool pSkipCallback = false)`
- `object GetValue()`

### `NeoModLoader.api/ModConfigSelectOptionCodec.cs`
- `int ClampIndex(int pIndex, int pOptionCount)`
- `int CountOptions(IEnumerable<string> pOptions)`

### `NeoModLoader.api/ModDeclare.cs` — `ModDeclare`
- `Sprite GetIcon()`
- `string GetDisplayName()`
- `string GetDisplayAuthor()`
- `string GetDisplayVersion()`
- `string GetDisplayDesc()`
- `List<string> GetAIChecklistItems()`
- `string GetAIAttributionDisplay()`
- `bool HasTag(string tag)`
- `void ToggleTag(string tag)`
- `void Save()`

### `NeoModLoader.api/ModDeclareExtensions.cs` — `ModDeclareExtensions`
- `Version ParseVersion(this ModDeclare pModDeclare)`
- `bool TryGetDeclaration(this Assembly pModAssembly, out ModDeclare pModDeclare)`

### `NeoModLoader.api/ModFeature.cs` — `ModFeature`
- `bool Init()`
- `bool PostInit()`

### `NeoModLoader.api/ModFeatureManager.cs` — `ModFeatureManager`
- `bool Init()`
- `void InstantiateFeatures()`
- `void Init()`
- `void PostInit()`

### `NeoModLoader.api/ModFeatureRequirementList.cs` — `ModFeatureRequirementList`
- `IEnumerator<Type> GetEnumerator()`

### `NeoModLoader.api/ModTypeEnum.cs` — `ModTypeEnum`

### `NeoModLoader.api/VirtualMod.cs` — `VirtualMod`
- `ModDeclare GetDeclaration()`
- `GameObject GetGameObject()`
- `string GetUrl()`
- `void OnLoad(ModDeclare pModDecl, GameObject pGameObject)`

### `NeoModLoader.constants/CoreConstants.cs` — `CoreConstants`

### `NeoModLoader.constants/Others.cs` — `Others`

### `NeoModLoader.constants/Paths.cs` — `Paths`

### `NeoModLoader.services/DebugService.cs` — `DebugService`, `Debugger`
- `void loghook(MethodBase __originalMethod, object[] __args)`
- `void prefix(out long __state)`
- `void postfix(MethodBase __originalMethod, long __state)`
- `void finalizer(Exception __exception, MethodBase __originalMethod)`
- `void AddHandler(Action<MethodBase, T> handler)`
- `void Attach(Assembly assembly, Func<MethodBase, bool> predicate = null)`
- `void Attach(Type Type, Func<MethodBase, bool> predicate = null)`
- `void Attach(MethodBase method)`
- `bool IsDebuggable(MethodBase method)`

### `NeoModLoader.services/DoNotDebug.cs` — `DoNotDebug`

### `NeoModLoader.services/HarmonyPatcher.cs` — `HarmonyPatcher`
- `void Add(Assembly assembly)`
- `bool Add(Type type)`
- `void Patch(Type type)`
- `bool Patch(int Num)`
- `void PatchAll()`
- `void Sort(IComparer<Type> comparer)`
- `bool PatchNext(out Type type)`
- `bool PatchRandom(out Type type)`

### `NeoModLoader.services/InstalledMod.cs`
- `InstalledModStatus ResolveStatus(ModState pState, bool pDisabled, bool pMissingDependency, bool pNeedsRestart, bool pUpdateAvailable)`
- `ModSource DetectSource(ModTypeEnum pModType, bool pIsWorkshopLoaded, string pFolderPath, string pModsPath, string pNativeModsPath)`
- `bool TryGetWorkshopId(string pFolderPath, ulong pGameId, out ulong pFileId)`

### `NeoModLoader.services/InstalledModQuery.cs`
- `List<InstalledMod> Apply(IEnumerable<InstalledMod> pMods)`

### `NeoModLoader.services/LogService.cs` — `LogService`
- `void Reset(string message, LogType type)`
- `void PullAllConcurrentLogToCurrentThread()`
- `void LogInfoConcurrent(string message)`
- `void LogWarningConcurrent(string message)`
- `void LogErrorConcurrent(string message)`
- `void LogException(Exception exception)`
- `void LogError(string message)`
- `void LogWarning(string message)`
- `void LogInfo(string message)`
- `void LogStackTraceAsInfo()`
- `void LogStackTraceAsWarning()`
- `void LogStackTraceAsError()`

### `NeoModLoader.services/ModCompileLoadService.cs` — `ModCompileLoadService`, `EmbededResources`
- `void loadMods(List<ModDeclare> mods_to_load)`
- `void LoadMod(ModDeclare pMod)`
- `bool TryInitMod(IMod mod)`
- `void PostInitMod(IMod mod)`
- `bool IsModLoaded(string uid)`
- `bool TryCompileModAtRuntime(ModDeclare pModDeclare, bool pForce = false)`
- `bool TryCompileAndLoadModAtRuntime(ModDeclare mod_declare)`
- `bool TryEnableMod(ModDeclare pModDeclare)`
- `void DisableMod(ModDeclare pModDeclare)`
- `void loadInfoOfBepInExPlugins()`
- `void Initialize(Button button)`
- `Sprite LoadSprite(string name, float pivotX = 0, float pivotY = 0, float pixelsPerUnit = 1f)`

### `NeoModLoader.services/ModDepenSolveService.cs`
- `void InitializeGraph(IEnumerable<ModDeclare> pMods)`
- `ModEnablePlan BuildStartupEnablePlan()`
- `ModEnablePlan BuildRuntimeEnablePlan(ModDeclare pTargetMod)`
- `void CommitEnablePlan(ModEnablePlan pPlan)`
- `void RollbackEnablePlan(ModEnablePlan pPlan)`
- `void MarkModLoaded(ModDeclare pModDeclare)`
- `void SetModDesiredEnabled(ModDeclare pModDeclare, bool pDesiredEnabled, bool pSave = true)`
- `ModDependencyNode EnsureNode(ModDeclare pModDeclare)`

### `NeoModLoader.services/ModDownloadService.cs`
- `CatalogStatus CheckSteam()`
- `void Download(ModListing pListing)`
- `ListingStatus GetStatus(ModListing pListing)`
- `int UpdateAll()`
- `bool HasUpdate(ModDeclare pMod)`
- `bool NeedsRestart(string pModUid)`

### `NeoModLoader.services/ModEnablePlan.cs`
- `void SetFailure(string pFailureReason)`

### `NeoModLoader.services/ModHubSettings.cs`
- `ModHubSettings Load(string pPath)`
- `void Save()`
- `void Save(string pPath)`

### `NeoModLoader.services/ModListing.cs`
- `bool HasTag(string pTag)`

### `NeoModLoader.services/ModListingQuery.cs`
- `List<ModListing> Apply(IEnumerable<ModListing> pListings, DateTime pNow, Func<ModListing, ListingStatus> pStatus, Func<ulong, string> pAuthorName, IReadOnlyDictionary<ulong, int> pTrendingRank)`
- `ListingStatus ResolveStatus(DownloadEntry pEntry, WorkshopItemState pState)`

### `NeoModLoader.services/ModManagerService.cs`
- `List<InstalledMod> GetInstalledMods()`
- `InstalledMod Describe(ModDeclare pMod)`
- `DependencyState GetDependencyState(string pModUid)`
- `Sprite GetIcon(ModDeclare pMod)`
- `void Toggle(ModDeclare pMod)`
- `int CountDisabled()`
- `int CountEnabled()`
- `void EnableAll()`
- `void DisableAll()`
- `ModConfig GetConfig(ModDeclare pMod)`
- `bool CanReload(ModDeclare pMod)`
- `bool CanDelete(InstalledMod pMod)`

### `NeoModLoader.services/ModReloadService.cs` — `ModReloadService`
- `bool CanReload(ModDeclare pModDeclare)`
- `bool HotfixMethods(IReloadable pMod, ModDeclare pModDeclare)`
- `bool ReloadMod(ModDeclare pModDeclare)`
- `bool ReloadMod(IReloadable pMod, ModDeclare pModDeclare)`
- `bool ReloadResources(IMod pMod)`
- `void ReloadLocales(IMod pMod)`

### `NeoModLoader.services/ModWorkshopService.cs`
- `void Init()`
- `Promise UploadMod(IMod mod, string changelog, string uploadName = null)`
- `Promise TryEditMod(ulong fileID, IMod mod, string changelog)`
- `string UpdateDescriptionDisclaimer(string steamDescription, ModDeclare mod_decl)`
- `string GetAISteamTag(ModDeclare mod_decl)`
- `string BuildModDescription(ModDeclare mod_decl)`
- `string BuildAIDisclaimer(ModDeclare mod_decl)`
- `void FindSubscribedMods()`
- `ModDeclare GetNextModFromWorkshopItem()`

### `NeoModLoader.services/ModWorkshopServiceUnix.cs`
- `void UploadModLoader(string changelog)`
- `Promise UploadMod(string name, string description, string previewImagePath, string workshopPath, string changelog, string aiTag = null, List<string> extraTags = null)`
- `Promise EditMod(ulong fileID, string previewImagePath, string workshopPath, string changelog, ModDeclare mod_decl)`
- `ModDeclare GetNextModFromWorkshopItem()`
- `bool IsSteamOnline()`
- `WorkshopItemState GetItemState(ulong pFileId)`
- `Task<bool> SubscribeAsync(ulong pFileId)`
- `Task<bool> UnsubscribeAsync(ulong pFileId)`
- `bool StartDownload(ulong pFileId)`

### `NeoModLoader.services/ModWorkshopServiceWindows.cs`
- `void UploadModLoader(string changelog)`
- `Promise UploadMod(string name, string description, string previewImagePath, string workshopPath, string changelog, string aiTag = null, List<string> extraTags = null)`
- `Promise EditMod(ulong fileID, string previewImagePath, string workshopPath, string changelog, ModDeclare mod_decl)`
- `ModDeclare GetNextModFromWorkshopItem()`
- `bool IsSteamOnline()`
- `WorkshopItemState GetItemState(ulong pFileId)`
- `Task<bool> SubscribeAsync(ulong pFileId)`
- `Task<bool> UnsubscribeAsync(ulong pFileId)`
- `bool StartDownload(ulong pFileId)`

### `NeoModLoader.services/WorkshopAuthorNames.cs`
- `string Get(ulong pSteamId)`

### `NeoModLoader.services/WorkshopCatalog.cs`
- `void SetUnavailable(CatalogStatus pStatus)`
- `void Cancel()`

### `NeoModLoader.services/WorkshopDownloadQueue.cs`
- `DownloadEntry Find(ulong pFileId)`
- `DownloadEntry Enqueue(ModListing pListing)`
- `void Cancel(ulong pFileId)`

### `NeoModLoader.services/WorkshopItemStateCache.cs`
- `WorkshopItemState Get(ulong pFileId)`
- `void Invalidate(ulong pFileId)`
- `void Clear()`

### `NeoModLoader.ui/AIConfirmWindow.cs`
- `void ShowWindow(string pMessage, Action pOnConfirm)`
- `void ShowWindow(string pMessage, string pConfirmText, Action pOnConfirm, string pBackText = "Back", Action pOnBack = null)`

### `NeoModLoader.ui/AIDisclosureWindow.cs`
- `void ShowWindow(IMod pMod, Action pOnConfirm)`

### `NeoModLoader.ui/ConfirmWindow.cs`
- `void ShowWindow(string pMessage, Action pOnConfirm)`
- `void OnNormalEnable()`
- `void OnNormalDisable()`

### `NeoModLoader.ui/InformationWindow.cs` — `InformationWindow`
- `void ShowWindow(string info, Action on_close = null)`
- `void OnNormalDisable()`
- `void HideWindow()`
- `void Back()`

### `NeoModLoader.ui/ModBrowserPage.cs`
- `void OnNormalEnable()`
- `void OnNormalDisable()`

### `NeoModLoader.ui/ModConfigureWindow.cs` — `ModConfigureWindow`
- `void Setup(string id, Dictionary<string, ModConfigItem> items)`
- `void Setup(ModConfigItem pItem)`
- `void ShowWindow(ModConfig pConfig)`
- `void OnNormalEnable()`
- `void OnNormalDisable()`

### `NeoModLoader.ui/ModHubListPage.cs`
- `void OnNormalEnable()`
- `void OnNormalDisable()`

### `NeoModLoader.ui/ModInfoWindow.cs`
- `void ShowWindow(ModDeclare pMod)`
- `void OnNormalEnable()`

### `NeoModLoader.ui/ModUploadModeWindow.cs`
- `void ShowWindow(IMod mod)`

### `NeoModLoader.ui/ModUploadWindow.cs`
- `void ShowWindow(IMod mod, bool isUpdate = false)`
- `void ExecuteDirectUpload(IMod mod)`

### `NeoModLoader.ui/ModUploadingProgressWindow.cs` — `UploadProgress`
- `void Report(float value)`
- `void Reset()`
- `UploadProgress ShowWindow()`
- `void OnNormalEnable()`
- `void OnNormalDisable()`
- `void FinishUpload()`
- `void ErrorUpload(Exception obj)`

### `NeoModLoader.ui/UIManager.cs`
- `void init()`

### `NeoModLoader.utils/AssetBundleUtils.cs` — `AssetBundleUtils`
- `WrappedAssetBundle GetAssetBundle(string name)`
- `WrappedAssetBundle LoadFromFile(string pPath, bool pForceReload = false)`
- `WrappedAssetBundle[] LoadFromFolder(string pFolder)`

### `NeoModLoader.utils/AssetLinker.cs` — `AssetLinker`
- `void AddToLibrary(Asset Asset)`
- `Type GetAssetFromName(string Name)`
- `Asset AddAsset(Asset Asset)`
- `void AddAssets(bool Link = true)`
- `void AddCustomLinker(Type Type, Linker Linker)`
- `void LinkAsset(Asset asset)`
- `void LinkAssets()`
- `Asset LoadFile(string FilePath)`
- `void SaveFile(string FilePath, Asset Asset)`
- `void GenerateZombie(ActorAsset Asset)`
- `void LinkWithAchievment(BaseUnlockableAsset Asset)`
- `void LinkActorAsset(Asset asset)`

### `NeoModLoader.utils/BenchUtils.cs`
- `void Start(string key)`
- `float End(string key)`

### `NeoModLoader.utils/ChannelContainer.cs` — `ChannelContainer`

### `NeoModLoader.utils/CustomAudioManager.cs` — `CustomAudioManager`
- `ChannelContainer LoadDrawingSound(string pSoundPath, float pX, float pY)`
- `ChannelContainer LoadCustomSound(string WAVName, float pX, float pY, Transform AttachedTo = null)`
- `void ModifyWavData(string ID, float Volume, SoundMode Mode, int LoopCount = 0, bool Ramp = false, SoundType Type = SoundType.Sound)`
- `void ClearAllCustomSounds()`
- `void SetChannelPosition(ChannelContainer channel, float pX, float pY)`
- `void SetChannelPosition(Channel channel, float pX, float pY)`

### `NeoModLoader.utils/DelegateExtentions.cs` — `DelegateExtentions`
- `Type[] GetDelegateParameters(this Type delegateType)`
- `Delegate AsDelegate(this string String, Type DelegateType = null)`
- `string AsString(this Delegate pDelegate, bool IncludeType = false)`

### `NeoModLoader.utils/GitIgnoreRuleSet.cs`
- `void AddRule(string line)`
- `bool IsIgnored(string relativePath, bool isDirectory)`

### `NeoModLoader.utils/GitIgnoreUtils.cs`
- `GitIgnoreRuleSet GetRuleSet(string folderPath)`

### `NeoModLoader.utils/HarmonyUtils.cs` — `HarmonyUtils`
- `int FindCodeSnippet(List<CodeInstruction> pCodes, out List<CodeInstruction> pResult, params BaseInstPredictor[] pSnippetPredictors)`
- `int FindCodeSnippetIdx(List<CodeInstruction> pCodes, params BaseInstPredictor[] pSnippetPredictors)`
- `CodeInstruction FindInst(List<CodeInstruction> pCodes, BaseInstPredictor pPredictor)`
- `bool HasPatches(this Type type)`

### `NeoModLoader.utils/HttpUtils.cs` — `HttpUtils`
- `HttpResponseMessage Get(string url, Dictionary<string, string> headers)`
- `string Post(string url, Dictionary<string, string> @params, Dictionary<string, string> headers = null, double timeout = 30.0)`
- `string Request(string url, string param = "", string method = "get")`

### `NeoModLoader.utils/InternalResourcesGetter.cs`
- `long GetLastWriteTime()`
- `string GetCommit()`
- `Sprite GetIcon()`
- `Sprite GetIconFrame()`
- `Sprite GetGitHubIcon()`
- `Sprite GetReloadIcon()`
- `Sprite GetWindowEmptyFrame()`
- `Sprite GetWindowBigCloseSliced()`
- `Sprite GetWindowVertNamePlate()`
- `Sprite GetBadgeSprite(string path_under_resources)`

### `NeoModLoader.utils/ModDependencyGraph.cs` — `ModDependencyGraph`
- `ModDependencyNode RegisterMod(ModDeclare pModDecl, bool pDesiredEnabled = false, bool pLoaded = false)`
- `bool TryGetNode(string pModUID, out ModDependencyNode pNode)`
- `void RebuildEdges()`

### `NeoModLoader.utils/ModDependencyNode.cs` — `ModDependencyNode`
- `void UpdateDeclaration(ModDeclare pModDecl)`
- `List<string> GetAdditionReferences(bool recursive = true)`

### `NeoModLoader.utils/ModDependencyUtils.cs`
- `string ParseDepenNameToPreprocessSymbol(string pDepenName)`
- `string BuildMissingDependencyMessage(ModDeclare pModDeclare, IEnumerable<string> pMissingDependencies)`
- `string BuildIncompatibleModMessage(ModDeclare pModDeclare, IEnumerable<string> pIncompatibleMods)`
- `string BuildCircularDependencyMessage(ModDeclare pModDeclare)`
- `List<List<ModDependencyNode>> PartitionModsCompileStagesFromDependencyTopology(IEnumerable<ModDependencyNode> pNodes)`
- `List<ModDependencyNode> SortModsCompileOrderFromDependencyTopology(IEnumerable<ModDependencyNode> pNodes)`

### `NeoModLoader.utils/ModInfoUtils.cs`
- `void InitializeModCompileCache()`
- `string TryToUnzipModZip(string pZipFile)`
- `void CheckModsFolder(string pFolderPath, HashSet<string> pFindModsIDs, List<ModDeclare> pModsToFill, bool pLogModJsonNotFound = true)`
- `List<ModDeclare> findAndPrepareMods()`
- `ModDeclare recogMod(string pModFolderPath, bool pLogModJsonNotFound = true)`
- `List<ModDeclare> recogBepInExMods()`
- `ModDeclare recogBepInExMod(string folder, Assembly pAssembly)`
- `bool TryGetRecognizedMod(string pModUID, out ModDeclare pModDeclare)`
- `ModDeclare EnsureRecognizedMod(ModDeclare pModDeclare)`
- `bool TryFindMod(string pModUID, out ModDeclare pModDeclare)`
- `bool isModDisabled(string pModUID)`
- `void setModDisabled(string pModUID, bool pDisabled, bool pSave = true)`

### `NeoModLoader.utils/OtherUtils.cs` — `OtherUtils`
- `string GetStackTrace(int skip_frames = 0, string indent = "")`
- `bool CalledBy(string pMethodName, Type pTypeConstraint, bool pSearchAll = false)`

### `NeoModLoader.utils/PriorityQueue.cs` — `PriorityQueue`
- `IEnumerator<T> GetEnumerator()`
- `T Peek()`
- `int Enqueue(T x)`
- `T Dequeue()`

### `NeoModLoader.utils/ResourcesPatch.cs` — `ResourcesPatch`
- `ResourceTreeNode Find(string path, bool createNodeAlong = false, bool visitLast = true)`
- `void Add(string path, UnityEngine.Object obj)`
- `void AddFromFile(string path, string absPath, AssetLinker Linker)`
- `void PatchResource(string pPath, UnityEngine.Object pObject)`

### `NeoModLoader.utils/SerializableAsset.cs` — `SerializableAsset`
- `void Serialize(Asset Asset, SerializableAsset asset)`
- `SerializableAsset FromAsset(Asset Asset)`
- `void Deserialize(SerializableAsset Asset, Asset asset)`
- `Asset ToAsset(SerializableAsset Asset, Type AssetType)`

### `NeoModLoader.utils/SoundMode.cs` — `SoundMode`

### `NeoModLoader.utils/SoundType.cs` — `SoundType`

### `NeoModLoader.utils/SpriteLoadUtils.cs` — `SpriteLoadUtils`, `SpecificSetting`
- `Sprite loadFromPath(string path)`
- `string ToString()`
- `Sprite LoadSingleSprite(string path)`
- `Sprite[] LoadSprites(string path)`

### `NeoModLoader.utils/SystemUtils.cs` — `SystemUtils`
- `void CmdRunAs(string[] parameters)`
- `void BashRun(string[] parameters)`
- `List<string> SearchFileRecursive(string path, Func<string, bool> fileNameJudge, Func<string, bool> dirNameJudge)`
- `List<string> SearchFileRecursive(string path, Func<string, bool> fileNameJudge, Func<string, string, bool> dirPathJudge)`
- `void CopyDirectory(string pSource, string pTarget)`

### `NeoModLoader.utils/WorkshopThumbnails.cs`
- `void Request(string pUrl, object pOwner, Action<Sprite> pOnLoaded)`
- `void Release(object pOwner)`

### `NeoModLoader.utils/WrappedAssetBundle.cs` — `WrappedAssetBundle`
- `string[] GetAllAssetNames()`
- `string[] GetAllScenePaths()`

