# Device module Antd migration (phases 1–2)

Opt-in integration of Vktun.Antd.Wpf 2.0.0-preview.1 into the actual Prism DeviceModule. Default builds retain the original XAML and do not restore Antd.

| View | Replacement | Retained |
|---|---|---|
| DeviceManagementView | ProTable, three Table controls, Antd buttons, scoped theme, resizable master/detail | Existing Prism view class, ViewModel, device/point/command services, selection and command bindings, native tabs, existing enable switch and execute button |
| HistoryQueryView | Searchable Select (device and point code), range Select, Antd buttons and Table | Existing date/time pickers, ScottPlot TrendPlot and bridge, history query/export commands, status and statistics |

DeviceManagement currently fetches the full catalog; ProTable pagination is explicitly disabled. History is limited by the existing ViewModel's 2000-point sampling, not a new paging scheme. No changes to device writes, permissions, navigation registration, logging or persisted data.

## Build the real host

On Windows, with .NET 10 and local Core/Wpf preview packages:

```powershell
pwsh ./scripts/build-antd-device-preview.ps1 -PackageDirectory 'D:\NuGet\AntdPreview'
```

This builds the real host with `UseAntdPreview=true`. It does not start the app or connect to a database. For local GUI validation, use your existing configuration/startup procedure and the opt-in Release executable. Do not execute commands against real equipment during UI acceptance; use a test environment. Default rebuild (without the flag) restores legacy views; clean/rebuild when switching flags.

CI verifies command/data binding strings and builds both the default host and the opt-in host from locally packed pinned upstream source. Runtime selection/command behavior, mixed HandyControl/Antd popups and actual dark/light visuals remain manual gates. Scope uses the existing host theme marker, maps Light to Enterprise and Dark to IndustrialDark, and never installs Antd resources globally.

## Phase 2 additions

- DeviceMonitorView: Antd Table and refresh button, token-based alarm row backgrounds and explicit bad-quality text; retains ListBox selection, pause command, status brushes and ScottPlot rendering. Adds resizable list/chart regions.
- ReportCenterView: all three report tables, Select, Input and Antd action buttons; preserves original report kind/date/time filters, native tabs, chart/export services and command bindings.
- Corrects phase 1 XAML property element compilation errors; source verifier now rejects attributes on property elements.

## Next phases

1. Validate these two views with simulated/test devices and real permissions.
2. Validate migrated read-only monitoring and report views, including alarm contrast and actual export.
3. Migrate edit dialogs only after validation and safe write paths are tested.
4. Migrate shell and global themes last; retire HandyControl only after all remaining dependencies are audited.

## Phase 3 — AccountModule

The same `UseAntdPreview=true` switch selects three AccountModule alternate views. Native production XAML, navigation registrations, services, session checks, authorization, audit and password handling are unchanged.

- UserManagementView: ProTable, Input, Table, Antd action buttons; original server-side previous/next commands and page display retained because setting PageIndex alone does not load data. User edit popup and enable switch remain unchanged. ProTable's built-in pagination is disabled.
- RoleManagementView: Table, Antd buttons/Space; original role edit and permission assignment dialogs/commands remain unchanged.
- OrganizationManagementView: Antd Tree with explicit Children hierarchy and inherited node template; retains SelectedItemChanged and IsExpanded/IsSelected bindings. Two member tables and inputs use Antd. Add/remove member buttons use existing command CanExecute rather than the previous mismatched BooleanToVisibilityConverter for IsEnabled.
- AccountModule owns a scoped theme bridge with the same host marker, not a global resource override.

Authorization tree / permission assignment, authentication, password changes, and edit dialogs are explicitly not migrated yet. Source contract verification is not a runtime authorization test. Validate user page queries, permission denial, organization member movement, and visual behavior in a non-production environment before enabling by default.

## Phase 4 — audit and settings

AuditLogView: Table, Input, Select and Antd buttons; preserves date filters, original detail text, audit export and selection.
SystemSettingsView: scoped theme, Antd Checkbox and save/reset Button; preserves the existing integer timeout editor, validation range and save logic.
AlarmConfigView: scoped theme, Antd Input for single-line text, Checkbox, Select, Button and Divider; list selection styling and splitter. Retains HandyControl NumericUpDown for threshold/priority/timeout and multiline description editor until upstream binding and input semantics are verified. Existing alarm settings commands and data model untouched.

Permission assignment is currently a flat list of independently selected permission IDs. Parent-child cascade would change authorization semantics, so no automatic propagation is introduced. Any future tree grouping must preserve explicit granted IDs. No runtime validation or production changes are claimed.

## Phase 5 — permission and edit dialogs

PermissionManagementView uses Antd Table, Select, Input, Checkbox and Button, with semantic status colors and loading/empty feedback. The HandyControl drawer, editable module ComboBox, sort-order editor and multiline description remain intentionally unchanged until their interaction contracts are verified.

PermissionAssignDialog groups the existing Permissions collection by Permission.Module via a view-local CollectionViewSource. Each checkbox remains bound to the original PermissionItem.IsSelected; no parent/group checkbox or cascade grant is introduced. Select all, clear all, confirm and cancel remain the existing commands. UserEditDialog and RoleEditDialog replace single-line fields, checkboxes and buttons. Native PasswordBox and its command parameter, multiline fields, Popup and HandyControl Window shells are retained. No password storage, hashing, role ID, audit, or authorization service changes.

Upstream package CI is pinned to 963f7d5 (numeric/date editor binding fix verified upstream). This does not imply runtime validation of the mixed controls. Verify authorization denial, explicitly granted IDs, cancellation and password creation in a test environment before enabling by default.

## Phase 6 — device configuration dialogs and integer editors

DeviceEditDialog, PointEditDialog and CommandEditDialog now use scoped Antd Input, ComboBox, Checkbox and Button; preserve the existing HandyControl window shell, multiline connection JSON/description and all confirmation commands. The protocol ComboBox inherits native SelectionChanged behavior and retains the existing event bridge. Command WriteValue stays a string, never implicitly converted to numeric values. Point AlarmHigh/AlarmLow and AlarmConfig ThresholdMin/ThresholdMax remain the original editors because their data type is decimal? (null means disabled); the Antd InputNumber currently uses double?, which cannot preserve arbitrary decimal precision.

System timeout, acknowledge timeout, priority and permission sort order are migrated to InputNumber with original integer limits, Precision=0 and Step=1. Save buttons are disabled on null editor values or WPF binding errors. AuditLogView date-only filters use the verified Antd DatePicker Value binding, with clearing disabled. No changes to the existing time-range DateTimePickers, alarm logic, device write logic, authentication or services. Runtime editor validation, keyboard commit behavior and actual configuration persistence remain acceptance gates.

## Phase 7 — authentication presentation and admin workspace

LoginView keeps its original native PasswordBox, reveal text box, toggle and event callbacks, original LoginCommand parameter and error/loading presentation. Username, remember-password checkbox and login button now use Antd controls. The branded sign-in surface stays explicitly light so existing illustration and password field colors remain legible. No credential persistence or authentication logic changes.

ChangePasswordView uses a scoped Antd-themed card and Antd action buttons, retaining all three named native PasswordBox controls, the original MultiBinding order and existing change/cancel commands. AdminSettingView uses Antd Tabs and the same five child views, with stable keys; no role/permission logic or navigation registration changes. Source checks preserve password control names, event bridges, ElementName references and admin child page types. The tests do not establish runtime authentication, session locking or permission enforcement.

Remaining: WorkshopModule, main shell and header, shared dialog/feedback services, decimal editors, full time pickers and password/window compatibility. Existing full-suite failures (report export and alarm threshold runtime) remain separate gates.

## Phase 8 — WorkshopModule

AlarmRecord is the implemented business page: Antd Card/Statistic for the three existing counts, Select and date-only DatePicker for nullable filters, Table loading/empty state and action buttons. Original alarm status converters, visibility rules, acknowledge/resolve/ignore commands and prev/next command parameters are unchanged. Pagination remains service-driven; no artificial paging, alarm operations or export behavior is added.

Dashboard retains existing Title and PageViews (page visits, not production metrics). Production, ProductionRecord, AuditRecord and SelfCheck are placeholders in the current source; Antd Card/Empty presents their not-yet-connected state instead of inventing production data or executing self-checks. Existing navigation registrations and ViewModels unchanged. This phase covers six view files, but only one has implemented business workflow.

The static contract verifier now handles views with zero command/data-source bindings; this fixes the prior AdminSettingView verification failure. It still checks all command/data bindings and literal alarm paging parameters. Windows build/runtime verification remains required.

## Phase 9 — host shell and navigation

Under UseAntdPreview=true, MainWindow inherits AntdWindow through a conditional base alias, preserving the original CLR type and Bootstrapper creation. HeaderRegion becomes an adjustable left navigation rail; ContentRegion remains the same single Prism content host. HeaderView uses grouped Antd buttons with the exact old navigation targets, command parameters and permission visibility bindings. Notification, alarm, theme and account commands remain the original HeaderViewModel implementation; the existing lock command is exposed when logged in. Account popup still delegates logout/change password/shutdown/close to the original handlers. No new navigation history, selected-route claim or multi-document tab caching is introduced. DefaultContentView uses a themed loading placeholder, not production data.

Shell/header scoped resources follow the existing Light/Dark marker. ThemeService normalizes persisted names and loads replacement dictionaries before swapping them, preserving the legacy theme keys and resource precedence. The public theme API and AppTheme key stay unchanged; only Enterprise/IndustrialDark are mapped today. HandyControl notification/dialog and lock-screen implementation are not replaced in this phase. Default host remains available by rebuilding without the opt-in flag. Actual startup, login, permission routing, lock/unlock, logout, dialog owner, focus and DPI remain runtime acceptance gates.


## Phase 10 — feedback and session presentation
AppAlarmView/AppNotificationView/LockScreenWindow gain opt-in Antd versions, retaining business commands, data sources and password parameter. Notification unread visibility is corrected. The centers are owned singleton windows closed on session lock/logout, rather than HandyControl notification shells. IUiFeedbackService provides a UI-library-neutral contract; the host uses predeclared Antd Alert surfaces for transient feedback (no Prism content reparenting), and legacy Growl fallback for non-migrated windows. Lock/unlock is the first caller. IUiDialogService uses a synchronous owned AntdWindow in preview mode, preserving bool confirmation and cancel semantics; native MessageBox is the fallback. Lock screen retains native PasswordBox and full-screen topmost window, adds close guard and disables/restores the main owner in preview. This is application-level locking, not OS security. Existing modules' direct Growl calls, legacy dialog paths and remaining numeric/date/time editors are still pending. Actual Windows runtime and security acceptance are mandatory.


## Phase 11 — direct feedback dependency cleanup

AccountModule's organization, permission assignment, role edit/management, system settings and user management view models now call IUiFeedbackService, including existing warning/error/success semantics. The organization, role and user management confirmation paths use IUiDialogService. Password reset results are displayed in an explicit result dialog, never in transient feedback, and are suppressed when the original requesting user's session is no longer logged in or is locked. Do not log or copy initial passwords into a notification feed.

Device management, history query and all three report children now receive the same feedback contract; existing protected notification/confirmation overrides remain available to tests. ReportCenter passes its injected service to child view models. The shared linked LegacyUiServices compatibility adapter preserves Growl/native confirmation for standalone hosts and existing constructor callers; headless confirmation never auto-confirms. The normal Prism host registers both contracts. The adapter is deliberately not an unconditional Antd dependency. Remaining direct MessageBox calls (including audit and workshop export), host fallback, legacy XAML, full date/time and decimal editors still require review before removing HandyControl.

Regression tests exercise injected warning feedback without a real window or service-side mutation. Latest pre-phase-11 Windows full suite: 216/216 passed; prior intermittent failures are not claimed fixed. Both host build variants and actual runtime flows must still be verified after these changes.


## Phase 12 — industrial editor integration

UseAntdPreview now pins upstream 6ad5451 (Windows/Core/Avalonia tests passed; package verification still pending at integration time). PointEditDialog and AlarmConfigView bind nullable decimal fields directly to DecimalInput, Precision=-1 (no new domain precision constraint), step 0.01; save disabled on invalid input. History and shift report custom times use DateTimePicker with AllowClear=false and existing DateTime properties. Query/export commands are guarded when active custom editors contain invalid input; preset choices and date-only report semantics retained. HistoryQuery observes both custom time properties and notifies CurrentSamples changes. PermissionManagement uses Antd Drawer with background disabled while open, explicit existing save/cancel only; overlay dismiss/escape disabled to preserve editing contract. No change to service APIs, database precision, alarm evaluation or authentication. Windows build and runtime validation still required.


### Timing regression follow-up

Report export regression now waits for the actual OpenExportedFileAsync invocation and the export command to finish, rather than File.Exists while the file may still be written. Threshold test uses a thread-safe event queue and waits for the actual alarm event plus repeated samples, with a bounded 30-second CI allowance. Exact single-creation/event assertions and payload checks are retained. No production service or threshold logic was changed to make the tests pass. Repeat CI is required to establish stability.


## Phase 13 — remaining window / indicator / switch controls

Five opt-in account/device dialog shells (role edit, permission assignment, device, point, command edit) inherit AntdWindow through a conditional base alias; default build still uses HandyControl Window. Set visible, enabled main window as Owner; keep existing ShowDialog, initialization and close callbacks. Increase window height to allow title chrome. Remaining LoadingCircle instances in alarm configuration, organization management, real-time monitoring, history and reports become Antd Spin with the same visibility/loading expressions. Device/user status switches become Antd Switch with original OneWay state bindings and commands, preserving the business command as sole authority. The pause action becomes an Antd Button with existing dynamic label, not an independent local toggle. Remove redundant HandyControl resources from permission management and replace residual close/execute buttons. Original PasswordBox and multiline fields remain unchanged until new upstream TextArea has passed CI.

This phase is not HandyControl removal: legacy XAML and compatibility adapters remain, and runtime window sizing, ownership, cancellation, switch rollback and device operation acceptance must be verified. No real device actions executed.


## Phase 14 — multiline editors and native password theme

Pin the tested upstream TextArea commit d67d8a2. Nine multiline/detail fields in the account/device preview views now use Antd TextArea (including connection JSON, device/point/command descriptions, remarks, alarm description, permission description and read-only audit detail). Preserve existing text bindings, wrapping, readonly state, original JSON placeholder binding and command parameters. No JSON parser or data-format changes.

Six native PasswordBox instances share the explicit Dbp.Antd.NativePasswordBox style from AccountModule/Themes/AntdNativePassword.xaml. Login keeps its existing embedded password/reveal layout and keyed derived style. The shared dictionary is compiled only for UseAntdPreview=true; no password wrapper, new password dependency property, storage, hashing or authentication changes. Runtime text input, IME, caret and password UX must be manually verified.

The existing CI view-contract script now fails on actual HandyControl elements/attached properties or explicit HandyControl resource URIs in the 32 preview XAML files. The build script reports the restored host package graph and supports an explicit -RequireNoHandyControl gate. The normal CI remains non-strict until host and compatibility dependencies are isolated; the project is NOT yet free of HandyControl. Legacy original views remain selectable by the default build. No package release or main merge.


## Phase 15 — strict preview dependency isolation

The AccountModule, DeviceModule and WpfWindow HandyControl PackageReferences are conditional on UseAntdPreview != true. WpfWindow's App.xaml keeps native theme markers/brushes and shared converters, but no HandyControl dictionaries; the legacy startup path inserts the two original skin dictionaries at their original precedence before Prism initialization. LightTheme/DarkTheme are native resource dictionaries and remain usable without HandyControl. The existing legacy Window aliases and notification/Growl branches compile only in the non-preview mode. The linked fallback adapter uses native MessageBox under preview when no injected UI service is provided; host feedback prefers predeclared Antd Alert surfaces and falls back to native messages for windows without a visible host. This fallback is intentionally modal, not an invisible transient notification. The native password implementation is unchanged.

CI now invokes -RequireNoHandyControl: fail if the resolved host project.assets.json or built .deps.json names a HandyControl package. The check targets the WpfWindow host and its transitive dependencies, not unrelated projects or historical source files. Old output files may remain in a reused bin directory; the dependency manifest is authoritative for the executable's dependency graph. Default build remains unchanged in feature selection and retains the legacy package. No removal from main or NuGet publication.

Prior phase 14: 32 preview XAML files passed the direct reference audit and the host build passed; all 218 tests passed, but coverage dropped to 26.91% (gate 32%) so full CI was not green. The coverage threshold is not relaxed. Strict build, runtime startup and repeated full-suite coverage verification are still required.


Strict mode also publishes the built preview into a new local directory (framework-dependent, no external deployment). It checks the published dependency manifest and file names, so a legacy DLL cannot pass the deployment gate. The general CI workflow runs unit coverage and integration tests separately, retaining the 32% line threshold and preserving failure status. The prior successful unit run recorded 50.65% total coverage, versus the later 26.91% with four unexpectedly zero-hit modules despite identical passing test count. Separation is a diagnostic hardening step, not proof of the underlying coverage failure's cause or resolution.


## Phase 16 — strict build fix and isolated UI smoke

The previous strict restore graph was free of HandyControl, but compilation failed at OrganizationService.cs:141, a missed Growl call in the child-organization deletion guard. It now reports via optional IUiFeedbackService and still rejects deletion before mutating any record or link. New regression test checks parent, child, association and warning.

Strict publish now starts the actual published WpfWindow in explicit --antd-preview-smoke mode (only built in preview), before Bootstrapper or any production configuration/database/session/industrial startup. It instantiates and loads the 31 migrated non-shell views using a dummy ViewModel factory, plus shell layout-only, in Light and Dark. It checks loaded sizes, exceptions, runtime assembly list and a 64-case success marker; a three-minute bounded process timeout is enforced. Native lock window close guard is released only inside the diagnostic harness. This is a visual-resource/template smoke test, not actual login, navigation, authorization, device commands, data bindings with live models or OS security verification. No database credentials or device network access used. Notification view also receives its missing local BooleanToVisibilityConverter.

Previous split CI: 218/218 unit tests passed with 50.65% total line coverage (32% gate). The integration project currently discovers no tests; it is not counted as a successful integration test suite. New strict smoke and regression are pending CI.


## Phase 17 — resource and cached-view lifecycle fixes

Source inspection identified two missing local StaticResource converters in the original and Antd AlarmConfigView: StringToColorConverter now returns a frozen solid brush from a color name or hex value, falling back to gray on invalid input; IdToTitleConverter maps zero/new versus existing IDs. Both view versions explicitly register the converters. Six theory cases cover valid and invalid colors and title selection.

DeviceMonitorView and HistoryQueryView subscribe only while loaded; detach clears the stored VM reference, and a later Loaded with the same DataContext resubscribes and redraws. Event callbacks marshal to the view dispatcher when necessary and recheck that the source VM is still attached. No采集、query or plotting calculations changed. Actual cached navigation and redraw behavior still require Windows acceptance. This phase does not introduce new theme profiles or tabs while the strict smoke run is pending.


### Strict smoke infrastructure correction

The phase-16 run proved the actual strict restore, build and clean publish were free of HandyControl. The first runtime smoke failed at MainWindow BAML because Prism RegionName requires the current container. The diagnostic now runs a framework-only PrismBootstrapper (no application registrations or modules, dummy view model factories) before loading any view. Each real shell gets a separate RegionManager, is shown, and must register both HeaderRegion and ContentRegion. The 64 layout cases remain required; no case is skipped or replaced by a mock shell. Phase-16 general CI passed 219/219 unit tests with 50.68% line coverage. These changes require a new Windows run.


### Maximized-window smoke correction

The e5882b8 strict run confirmed dependency isolation and fresh publish, then loaded all 31 preceding Light cases including both real Prism shell regions. The lock window failed only because the diagnostic forced ShowActivated=false on a maximized window, which WPF rejects. Preserve production WindowState and Topmost and allow activation for maximized diagnostic windows. No layout case removed. General CI passed 225/225 unit tests, 50.53% line coverage. Dark cases and full smoke completion remain unverified until the next run.


## Phase 18 — persisted desktop appearance

Phase 17 baseline fca9386 passed both CI checks, 225/225 unit tests, 50.53% coverage, strict no-HandyControl restore/build/publish, and all 64 Light/Dark layout cases with real Prism regions. This is a verified layout smoke baseline, not authenticated business acceptance.

The preview host now offers Enterprise, IndustrialDark, ModernFluent and Minimal through a left-sidebar appearance menu. Comfortable, Compact and Touch independently override preset density; Profile restores its upstream default. A single normalized AntdAppearance marker stores profile and density in the existing local settings service; old AppTheme Light/Dark migrates when the new setting is absent, and the legacy color setting remains valid. The appearance menu uses explicit selection commands (no accidental toggle when reselecting a profile); the old quick Light/Dark toggle remains. Four existing scoped token dictionaries resolve through one linked mapping rather than rebuilding business views. Login deliberately retains fixed Light mode because its illustrated design has fixed colors. Standard native controls and hard-coded page dimensions are not automatically density-scaled.

The smoke runner now requires 128 layout cases (32 views × four profiles), twelve live density changes on the real shell, actual theme seed verification and a persistence round-trip with in-memory settings; no real settings file is modified by the smoke test. Seven theory cases verify marker normalization, defaults and legacy migration. Current new commit still requires CI. No package version bump or merge.


### Phase 18 follow-up — theme resolver compilation and acceptance

The 0977fe6 strict job failed with CS0234: inside Vk.Dbp.* namespaces, the shared Dbp.Preview.Internal name was resolved relative to Vk.Dbp instead of the global namespace. All four scoped consumers and the smoke runner now explicitly qualify global::Dbp.Preview.Internal.AppearanceTokens. The existing linked shared implementation is retained; no new project dependency or duplicate resolver is introduced.

The smoke gate still requires 128 actual layout cases. Each view now also verifies its own applied theme mode and seed against its profile, with an explicit fixed-Light exception for LoginView. The final in-memory restart check saves ModernFluent + Touch, verifies the legacy Light setting, reconstructs ThemeService and checks the restored resource marker. The twelve live shell density checks remain. No production configuration or business services are accessed. The previous ordinary CI passed 232/232 tests and 50.62% line coverage; the previous strict compile failed, so the new Windows smoke result is still required.


## Phase 19 — truthful navigation completion

PrismNavigationService previously raised NavigationCompleted(success=true) immediately after RequestNavigate returned. Navigation may be deferred or cancelled by a view, so that event was not reliable for menu selection or future workspace tabs. Now the RegionManager callback reports the actual result and error; a per-request completion guard suppresses duplicate notifications. Existing synchronous InvalidOperationException/ArgumentException behavior and navigation parameters are preserved. Three unit cases cover deferred success, cancellation and synchronous failure. Sidebar selection/collapse and multiple-document lifetime are deliberately separate from this change; the active 128-case theme smoke gate remains unchanged. No production navigation or device commands executed.


### Phase 19 follow-up — navigation selection and sidebar layout

The 8a0bf7c baseline passed both checks: 232/232 unit tests, 50.53% line coverage, no-HandyControl strict publish, 128 layout/theme-token cases and 12 live density changes/persistence. HeaderViewModel now listens to successful navigation completion, clears non-menu or no-longer-permitted routes, and removes its subscription on disposal. Eleven existing navigation buttons highlight only the active successful route using theme-aware primary styling. The original commands, permission visibility bindings and region names are unchanged. The opt-in shell adds a keyboard-accessible collapse/expand control outside HeaderRegion; hiding the rail retains its region instance and restores its previous in-session width. The smoke runner verifies width restoration and both region identities in all four themes. Width is not persisted across restarts. No tab cache or permission policy changes. The new navigation and layout changes still require CI and authenticated interaction acceptance.


### Phase 19 Prism 9 compatibility correction

The a986264 CI failed because Prism 9.0.537 NavigationResult exposes Success/Exception, not the older Result/Error properties. Verified against the exact upstream release commit 38c6006. The service now calls the actual IRegionManager four-argument interface method with INavigationParameters (empty by default); tests mock that interface method rather than a convenience extension. Added callback exception and parameter preservation coverage. Both the repaired CI and the sidebar smoke cases remain to be verified.


## Phase 20 — route workspace state foundation

WorkspaceRouteState is a library-neutral, UI-thread-owned route-shortcut model, not a document cache. It records only successful permitted shell routes; deduplicates; excludes parameterized URI routes; keeps selection on failed navigation; plans active close through an authorized neighbor or fallback; commits close only for the matching pending plan on success; prunes unauthorized shortcuts and invalidates pending plans on logout/session reset. Seven unit cases cover those contracts. The model intentionally holds no View, ViewModel, navigation parameter or user data. It is not yet wired to the WPF tab strip or session notifications: that integration must correlate the actual callback with the pending plan, gate parameter-object routes as well, and use the existing menu authorization service. Removing a shortcut does not dispose a Prism region view. No new cache/lifetime policy is implied. The current strict CI must be green before introducing the UI integration.


### Phase 20 — WPF route shortcut integration

The 151a368 baseline passed both CI checks: 243/243 tests, 50.99% line coverage, 128 layout cases, 12 density changes, persistence and strict no-HandyControl publish. MainWindow preview now displays a horizontally scrollable token-styled tab strip over the same ContentRegion. WorkspaceTabsViewModel uses the existing permission filter and session notifications, tracks only authenticated parameterless shell routes, correlates close/activation by empty derived NavigationParameters identity, ignores stale owned callbacks, pins Dashboard, prunes permissions and clears on logout/account replacement. Lock disables interaction. The controller is attached before initial navigation and disposed on shell close. Five controller unit cases and four shell smoke interaction cases cover callback cancellation, deduplication, session/permission cleanup and tab template rendering. The smoke uses synthetic callback navigation, not authenticated business views. Tabs are shortcuts, not cached documents: no existing Prism view is forcibly disposed and no new dirty-state or authorization policy is implemented. Actual form confirmation and cached view cleanup remain separate acceptance tasks. New CI is pending.


## Phase 21 — live view subscription lifetime and editor navigation guards

The dd855f6 ordinary CI passed 248/248 tests with 50.99% line coverage. Real-time monitor events now subscribe only while the actual view is loaded and unsubscribe on unload, with epoch checks to discard callbacks queued by an earlier activation. Catalog read sequence checks discard outdated results; a device refresh restores selection by ID against the new collection rather than retaining an old item. The existing Prism navigation load remains. A regression checks unload/reload and duplicate subscription prevention.

PermissionManagementViewModel and AlarmConfigViewModel implement Prism 9 IConfirmNavigationRequest: normal navigation is refused while their edit surface is open or a load/save is in progress, with a prompt to explicitly save/cancel or wait for completion. No draft is silently discarded during ordinary navigation. AdminSettingView forwards the outer Region guard to its named nested permission editor even when the inner tab is not selected. Explicit navigation to LoginView after logout is permitted, discarding an idle draft, so this guard cannot trap a signed-out user. It does not cancel already-started database writes. Three new guard unit cases cover edit, busy and logout states. This is not a field-level dirty tracker; inner tab switching, other editors, general Region cache purge on session changes, and cancellation of in-flight writes remain separate work. No changes to authorization, data collection or alarm evaluation. New CI and Windows interaction acceptance are required.


## Phase 22 — session-boundary region reset

The shell navigation service now accepts the existing IUserSession, dispatches navigation onto the WPF UI thread, and before a cross-session navigation (or explicit signed-out LoginView navigation) removes active and inactive ContentRegion views and clears the Prism journal. Same-session navigation preserves existing caching and normal editor guards. Removal deliberately does not call Dispose on arbitrary view/data-context objects that may be container-owned; the monitor unload subscription cleanup remains responsible for its events. Late completion notifications from an old identity are downgraded to failure. This is a cleanup of the navigation path, not a blanket security boundary for all direct Region callers or cancellation of already-started I/O. Login completes permission retrieval and required persistence/audit calls before publishing authenticated state, and UserSession clears previous permissions/lock fields when replacing an identity. Logout publishes signed-out state before identity field changes. Four regression cases cover removal order, old callback rejection, session replacement and logout ordering. Live database/credentials and actual session-switch UI acceptance remain unverified; latest CI required.


## Phase 23 — workspace operations and local layout preference

Add CloseOthers/CloseRight commands to the existing route shortcut controller and expose them through the WPF tab context menu. Dashboard stays pinned. For any group that includes the active route, the request navigates to the retained anchor first and only removes the group after the correlated successful callback. A failed or superseded callback cannot remove shortcuts. Inactive-only groups do not navigate. Ctrl+Tab and Ctrl+Shift+Tab request the next/previous permitted open route, wrapping at the end; pending requests and locked sessions reject interaction. Ordinary Prism editor guards are unchanged. The shell persists only a normalized width (200–340 DIP) and collapsed flag in AntdSidebarLayout via existing local settings, at splitter completion, keyboard splitter resize, toggle and window close. Invalid/nonfinite settings recover to a 240 DIP expanded default. No page identity, user information or business state is saved. Four controller test cases and seven settings cases are added. The four-theme shell smoke exercises bulk cancellation/success, cycling, restored collapsed width and persisted expansion using in-memory settings; it does not exercise actual OS keyboard input or right-click popups. No new page cache or disposal policy. Latest CI and manual interaction verification are still required.


## Phase 24 — permission-driven navigation catalog and search

The preview rail now renders the existing eleven shell routes through a grouped ItemsControl template instead of eleven manually duplicated buttons. ShellMenuDefinition carries group, order and searchable aliases without changing permission codes, provider IDs or authentication policy. ShellNavigationCatalog filters the existing visible-route predicate before matching all search terms against titles, routes, groups and aliases. HeaderViewModel rebuilds groups on query, navigation completion and permission/session changes; menu execution refreshes permissions and rechecks lock/visibility. Enter opens the first filtered result; Ctrl+K expands the rail and focuses the search input when available. The legacy header and account/tool commands remain. CI compares original literal route parameters with the catalog, still checks non-navigation commands, and checks the dynamic bindings. Six catalog unit cases and four theme-specific WPF template/search smoke cases are added; the smoke uses a deterministic synthetic model and does not start a business session. This is feature navigation search, not business-data search or a new authorization boundary. Latest CI and real keyboard interaction acceptance are required.

## Dependency security follow-up (2026-12-14)

The upstream Antd candidate `667fa00deb0aa01b9b45783f6d99d116b8793e0b` passed the [cross-repository pilot](https://github.com/Vktun/vktun.antd/actions/runs/49274098781) against downstream commit `14169655c025fb7de62e0a83d7120927b83ed839`: both host builds, 128 offline layout cases and strict no-HandyControl checks. No database or device engine startup. The downstream build nevertheless reported NU1902/NU1903 vulnerabilities and NU1701 framework fallback.

Infrastructure explicitly references MySqlConnector 2.6.1 ([GHSA-473q-m89c-ghf8](https://github.com/advisories/GHSA-473q-m89c-ghf8)) and System.Security.Cryptography.Pkcs 8.0.2 ([GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7), [GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx)). These are the minimum patched versions in the reviewed branches. SqlSugarCore versions, connection strings, TLS options and database/device code are unchanged. Runtime .NET servicing remains a separate deployment requirement. Verify the actual resolved graph and runtime manifests; a declared PackageReference alone is not acceptance.

The migration workflow now pins the green Antd candidate rather than its older source. Both legacy and preview restore use an opt-in strict audit of direct and transitive packages (moderate/high/critical and audit-source failures are errors), and explicitly check the reviewed versions in assets/deps and fresh preview deployment. The preview feed declares nuget.org as audit source, independently of package source mapping. CI still runs the offline 128-case smoke. Ordinary local restore remains unchanged except for the two dependency references. The new workflow must pass before claiming the vulnerabilities are remediated in the actual build.

SkiaSharp.Views.WPF 3.119.0 is deliberately unchanged: modern WPF assets in the 3.119 line may require targeting Windows 10.0.19041 rather than the current net10.0-windows7.0; review supported operating systems and real chart/GPU behavior before raising the application TFM or changing the plotting stack. NU1701 and CS1591 remain visible. Native DPI/accessibility, real database/TLS/permissions and rollback rehearsal remain open. No production connections or publication are part of these changes.

### Framework-provided Pkcs verification correction

Initial security run [49279427782](https://github.com/Vktun/desktop.boilerplate/actions/runs/49279427782) restored the default host under strict audit and verified MySqlConnector 2.6.1, but rejected the host assets because Pkcs was absent. Ordinary solution CI [49279427785](https://github.com/Vktun/desktop.boilerplate/actions/runs/49279427785) passed. This is consistent with .NET 10 [package pruning](https://learn.microsoft.com/nuget/consume-packages/package-references-in-project-files): the Windows Desktop shared framework supplies Pkcs and the SDK can omit the NuGet entry. The gate now checks the exact patched package if present and requires both host shared-framework minimum versions to be 10.0.13 or higher in runtimeconfig.json; the offline preview smoke verifies the actual loaded Pkcs informational version (8.0.2+ or 10.0.13+) and .NET 10 runtime patch. No pruning is disabled. The host explicitly sets RuntimeFrameworkVersion=10.0.13 for framework-dependent deployment. This is a new minimum runtime servicing requirement, not an OS/TFM change; install a current supported .NET 10 Desktop Runtime on the target machine. For self-contained deployments select a current patched runtime separately. The next CI must validate the actual generated runtimeconfig and loaded assembly evidence. Real database and TLS validation remains pending.

### Security gate passed; independent device-test follow-up

[Run 49280352850](https://github.com/Vktun/desktop.boilerplate/actions/runs/49280352850) passed both legacy and preview strict audit, verified MySqlConnector 2.6.1 in assets/deps/deployment, minimum .NETCore.App and WindowsDesktop.App 10.0.13, and the actual smoke process loaded .NET 10.0.16 and Pkcs 10.0.16 from Microsoft.WindowsDesktop.App. All 128 layout cases passed with no HandyControl/database/engine startup. [Ordinary CI 49280352872](https://github.com/Vktun/desktop.boilerplate/actions/runs/49280352872) instead reported 272/273 unit tests passed: StartAsync_FailingDevice_MarksFaultedWhileOthersKeepRunning timed out waiting five seconds for the initial healthy simulated sample. That failure does not establish a causal connection to security dependency changes. The prior ordinary CI was green.

The test now coordinates a simulated read failure only after the healthy device has produced a good sample, observes real Faulted and alarm events, waits for an actual engine retry that fails to connect, and requires a newer healthy snapshot after the retry. Each condition has a bounded 30-second deadline; after worker shutdown the mock must have created exactly one alarm for the uninterrupted failure period. This tests sustained healthy sampling rather than catching a transient state or relying on a five-second timing race. No engine, retry interval, database, or device-control behavior is changed. The scenario explicitly models failed reconnects; repeated successful connects followed by failed reads are a separate engine behavior and are not certified by this test. New CI evidence is required. NU1701 SkiaSharp and native hardware acceptance remain open.

### Populated chart rendering gate

[Ordinary CI 49285096482](https://github.com/Vktun/desktop.boilerplate/actions/runs/49285096482) passed all 273 unit tests, including the coordinated fault isolation case, with total line coverage 52.67%. The chart follow-up targets the remaining NU1701 warning without changing Windows TFM or plotting dependencies. In the existing offline preview smoke, the actual DeviceMonitorView and HistoryQueryView TrendPlot controls are exercised under all four profiles with 2,000 synthetic time-series points including NaN gaps, date/time axes, clear and replacement data. The plotting backend saves 640x360 offscreen PNGs; pixel checks require the distinct test curve to appear, disappear on clear and reappear on redraw. The 8 cases (24 images) are separate from the 128 layout cases. CI retains the smoke log and chart evidence, including partial results on failure. This directly tests the currently resolved plotting backend, not the ViewModel query/export path or native GPU/multi-monitor output. NU1701 remains visible and is not certified away; no production UI/engine/database behavior is modified. New CI execution is required.

### Actual history query-to-chart binding gate

The previous revision `90e19c6ade92d19446e39c2f480613ad937d8ae5` passed both [ordinary CI](https://github.com/Vktun/desktop.boilerplate/actions/runs/49286083703) and [strict migration CI](https://github.com/Vktun/desktop.boilerplate/actions/runs/49286083708). The downloaded [chart evidence](https://github.com/Vktun/desktop.boilerplate/actions/runs/49286083708/artifacts/16750698152) contains 24 PNGs, all 640x360, and a passing smoke log: each of eight cases has 7,766 target-magenta pixels in the initial and updated render, and zero after clearing. This validates offscreen rendering on the tested runtime, not native GPU or platform-wide compatibility; NU1701 remains visible.

The next offline smoke revision additionally binds a real HistoryQueryViewModel to the actual loaded HistoryQueryView with strictly in-memory history/catalog implementations and a throwing exporter. Each profile verifies the actual query command's device/point/range/2,000 cap, all chart X/Y values and NaN gaps, empty and non-numeric results, export state, subscription detachment when DataContext changes, and correct reattachment/replacement data. Saves one bound chart image per profile (four extra PNGs). The gate is separate from the eight direct plot cases and requires a fresh CI run. No real data, device commands, export dialogs, production ViewModel or plotting library versions are changed.
