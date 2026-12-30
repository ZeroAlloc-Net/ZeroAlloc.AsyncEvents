# Changelog

## [2.0.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v2.0.1...v2.0.2) (2026-12-30)


### Performance Improvements

* non-async dispatch and direct await of a lone pending handler ([#337](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/337)) ([a3e88d5](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/a3e88d5d903e661fc95df5043d6f01e519774059))

## [2.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v2.0.0...v2.0.1) (2026-11-22)


### Bug Fixes

* build the generator against Roslyn 5.0 so every .NET 10 SDK loads it ([#315](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/315)) ([3a633b7](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/3a633b774a35055452bf3083a1141d9f647c72de))

## [2.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.2.1...v2.0.0) (2026-11-21)


### ⚠ BREAKING CHANGES

* netstandard2.0, netstandard2.1 and net8.0 assets are no longer shipped, so consumers must target net10.0 or later; ZAAE001 is now an error instead of a warning. See the Behaviour change section of PR #312 for migration steps.

### Features

* target net10.0 and net11.0, drop netstandard2.0, netstandard2.1 and net8.0 ([80b0063](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/80b006326b2dd377555f38192e5bd91d752a0c8a))


### Bug Fixes

* report ZAAE001 as an error when a containing type is not partial, instead of a warning while nothing is generated ([80b0063](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/80b006326b2dd377555f38192e5bd91d752a0c8a))
* stop listing async INotify interfaces in the package description and tags, they ship in ZeroAlloc.Notify ([80b0063](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/80b006326b2dd377555f38192e5bd91d752a0c8a))

## [1.2.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.2.0...v1.2.1) (2026-11-16)


### Bug Fixes

* embed PDBs so Go to Definition shows the package source ([#300](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/300)) ([5fcf4ec](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/5fcf4ec88e7d920ed86497fc6aed9ed24433ee99))

## [1.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.12...v1.2.0) (2026-11-11)


### Features

* add net11.0 target ([#283](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/283)) ([a2c61be](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/a2c61be40987ce1a041575f8b57640b70574754b))


### Documentation

* add context7.json to claim the library on Context7 ([#285](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/285)) ([cb3c2d3](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/cb3c2d345c34d8abe5232ea8ebfbef945b9ec0f8))

## [1.1.12](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.11...v1.1.12) (2026-10-30)


### Tests

* assert empty generator runs directly ([#269](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/269)) ([83c17d1](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/83c17d1715174387e4896e61370a13f72e6d8211))

## [1.1.11](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.10...v1.1.11) (2026-10-18)


### Documentation

* re-run the benchmarks pinned, with three launches ([#257](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/257)) ([64828d8](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/64828d82d38c1b956ee858443220c6ec5fd67494))

## [1.1.10](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.9...v1.1.10) (2026-10-16)


### Documentation

* rewrite the readme as a product page ([#244](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/244)) ([c0bac24](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/c0bac24c85cb5ebaed40bdeed3c69db1ecb18dd0))

## [1.1.9](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.8...v1.1.9) (2026-10-15)


### Tests

* gate sequential invoke at zero allocations ([#237](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/237)) ([7f61bc4](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/7f61bc4fbc050da37c5e6569ec4e49253f91ab44))
* make the two-pending-faults ordering test deterministic ([#240](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/240)) ([70ad0b5](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/70ad0b5a657e85397ba9d62935aabfc11899aa4f)), closes [#238](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/238)

## [1.1.8](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.7...v1.1.8) (2026-10-11)


### Performance Improvements

* skip Task.WhenAll when every parallel handler completed synchronously ([#230](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/230)) ([0f15880](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/0f158801fe031e2304f156e736e030ad1d1e2d68)), closes [#229](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/229)

## [1.1.7](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.6...v1.1.7) (2026-09-30)


### Bug Fixes

* generate nested and generic classes with async events into the real class ([b70365f](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/b70365f90d2ac032ad729f8394ab6a0fb913feeb))
* name generated files after the class's namespace, containing types and arity ([#214](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/214)) ([432a51b](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/432a51b217d6f758aacbbcd92a255fc345ae7a89)), closes [#211](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/211)
* report classes whose names differ only in case instead of stopping the generator ([b70365f](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/b70365f90d2ac032ad729f8394ab6a0fb913feeb))

## [1.1.6](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.5...v1.1.6) (2026-09-28)


### Bug Fixes

* mark released public api as shipped and automate the move ([#209](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/209)) ([fbcb104](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/fbcb104d8ee269e0077e75bc29215d709cd7654a))

## [1.1.5](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.4...v1.1.5) (2026-09-27)


### Bug Fixes

* **ci:** pass the release version to the publish pack loop ([#206](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/206)) ([1f06da9](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/1f06da9cbd9583a9756b87b5e8dc930191ff0b97)), closes [#205](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/205)


### Code Refactoring

* remove ErrorProne.NET, enforce readonly structs with IDE0250/IDE0251 ([#203](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/203)) ([ee79a70](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/ee79a709737a4c6e3e9314806330693b202af4a9))

## [1.1.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.3...v1.1.4) (2026-09-20)


### Bug Fixes

* **ci:** pin the SDK floor at the .NET 10 GA band, not the newest patch ([#184](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/184)) ([dad5768](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/dad576852a7548faf22810a84710a2c182c15f46))

## [1.1.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.2...v1.1.3) (2026-09-19)


### Bug Fixes

* **ci:** stamp the assembly version when publishing from a manifest ([#176](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/176)) ([52d7178](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/52d7178a3bacab443aceea7c7680285b76e7810f))

## [1.1.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.1...v1.1.2) (2026-05-28)


### Documentation

* **backlog:** file aot-smoke coverage extension for exception/unsubscribe/cancellation paths ([#75](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/75)) ([ea1c6d2](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/ea1c6d2fd04a53e685f12213dca06c0434431785))

## [1.1.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.1.0...v1.1.1) (2026-05-12)


### Bug Fixes

* **readme:** absolute GitHub URLs so nuget.org links resolve ([#59](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/59)) ([2b2bb97](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/2b2bb975acfee6092a2f74b183c2e08c10382af0))

## [1.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.0.2...v1.1.0) (2026-05-01)


### Features

* lock public API surface (PublicApiAnalyzers + api-compat gate) ([#47](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/issues/47)) ([ee46619](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/ee466192ea2ab3b180dccc86d666874653e128e0))

## [1.0.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.0.1...v1.0.2) (2026-04-30)


### Bug Fixes

* stop publishing broken stand-alone generator nupkg ([13f0ad4](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/13f0ad4a29043000bb41d0fd084d642e441a5e0e))
* stop publishing broken stand-alone generator nupkg ([caed5ff](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/caed5ffcf67d4aa2368aec8d68c46b16cfbebdb5))

## [1.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v1.0.0...v1.0.1) (2026-04-29)


### Documentation

* **readme:** standardize 5-badge set ([c121310](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/c12131089bd69eb6aff5778d5ea3aa6d05896099))
* **readme:** standardize 5-badge set (NuGet/Build/License/AOT/Sponsors) ([fbadc20](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/fbadc20cda839b0d31a0eadc1532fe2d81db4f94))

## [1.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v0.3.0...v1.0.0) (2026-04-28)


### Miscellaneous Chores

* **release:** promote to 1.0.0 stability milestone ([d54e441](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/d54e4416fe4823afea8b5fa9a9ba4d8920e9a6cb))

## 1.0.0

Stability milestone — public API of `ZeroAlloc.AsyncEvents` is now considered stable. No code changes from 0.3.0; this release marks the transition out of pre-1.0 SemVer.

## [0.3.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v0.2.1...v0.3.0) (2026-04-01)


### Features

* add AsyncEventAttribute ([529fcf4](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/529fcf45d1cdcab561cb7693f38b014d122f6fac))
* add AsyncEventParser and models ([21fb894](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/21fb894502bf3485ee7aa69d5a21797c5f0bf9a9))
* add ZeroAlloc.AsyncEvents.Generator project ([da76d30](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/da76d30ada1183912c64022c8fab6f14c176d7be))
* implement AsyncEventWriter and AsyncEventGenerator ([f926486](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/f9264860c63eb67dccf07cde1dbbc5c5693c1528))


### Bug Fixes

* add frontmatter with slug: / to getting-started for root URL ([2ab91fb](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/2ab91fbd5f8640695723eb87a88501988c67f2cb))
* pack generator DLL into analyzers/dotnet/cs; add NoAttribute_NoOutput test ([012510a](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/012510a8a588883be8ef5f1cddf4641196373ea6))

## [0.2.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v0.2.0...v0.2.1) (2026-03-27)


### Bug Fixes

* add netstandard polyfills for IsExternalInit, RequiredMemberAttribute, CompilerFeatureRequiredAttribute ([806143f](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/806143f171bc896a982930744ac50ea09a8e9f60))

## [0.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/compare/v0.1.0...v0.2.0) (2026-03-27)


### Features

* add async event args classes ([94ffaac](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/94ffaacfaa976a794377dcf318cb60ccb1321b24))
* add AsyncEvent delegates and InvokeMode enum ([dd25a46](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/dd25a46067efc2dc0f64cb1f6aee93023e6ca1ec))
* add AsyncEventHandler&lt;T&gt; struct with lock-free register/unregister ([8c0e7e4](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/8c0e7e4e4018365da2cb11dafd2153b67db12967))
* add CancelableAsyncEventHandler with sequential cancel short-circuit ([9b3195f](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/9b3195f18380894d5f8e98ce278209f65395a0d4))
* add IAsyncEventArgs, ICancelable, SourcedAsyncEventArgs, CancelEventArgs ([2b28b4d](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/2b28b4d685948bfd3d638964d517989ab793c43e))
* add INotifyPropertyChangedAsync and related interfaces ([5a9b38d](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/5a9b38de67d23093fa2babe545498219b976d798))
* add InvokeAsync overload with mode override for field-level InvokeSequentially ([4f86f46](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/4f86f464f080b90d48706fb853b93f41df683fa2))
* add InvokeAsync with parallel (ArrayPool) and sequential modes ([adb1132](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/adb11320ac3d0d517773d8d41fdcc2a355994e0f))
* multi-target netstandard2.0/2.1, net8.0, net10.0 with AOT compatibility ([b49a466](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/b49a466126131ff08a77e8add8f1f3a8e60c793b))


### Bug Fixes

* target netstandard2.0 with System.Threading.Tasks.Extensions for ValueTask ([67b943c](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/67b943c3b5a2d72d030b7c0a0682228951246868))


### Performance Improvements

* add AsyncEventHandler benchmarks ([c404e6c](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/c404e6cfb394e6dcb1908ab7d2aa17cc0baf3778))
* add CancelableAsyncEventHandler benchmarks ([c5b9fe3](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/c5b9fe391f76b51370af79cf226cdd83477c026b))
* add framework comparison benchmarks (sync delegate, naive async, ZeroAlloc) ([f458509](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/f458509747c1b55e071d3c02b6059af705c06170))
* use ReadOnlySpan&lt;Task&gt; WhenAll overload on net10.0, document LTS-only TFM policy ([6664744](https://github.com/ZeroAlloc-Net/ZeroAlloc.AsyncEvents/commit/6664744d6500c674cc004ec5847977c0bcc748f8))
