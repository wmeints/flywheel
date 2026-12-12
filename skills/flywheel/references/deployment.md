# Deployment: Vite build during `dotnet publish`

A Flywheel app is only deployable when `wwwroot/build` (with `.vite/manifest.json`) ships with it.
**When you set up Flywheel in a project, always add the targets below to the host web project's
`.csproj`**, so `dotnet publish` runs the Vite build and puts the output in the publish folder. Nobody
then has to remember `npm run build`, and CI, Docker and `dotnet publish` from an IDE all work alike.

**Match the package manager used in development.** The snippet below uses npm. If the app calls
`.WithPnpm()` after `.AddVite(...)` (development runs `pnpm install`/`pnpm run dev`), or the project
has a `pnpm-lock.yaml`, apply the [pnpm](#pnpm) changes as well, and use pnpm in Docker and CI. A
deployment built with npm from a pnpm project ignores the lockfile and can ship different package
versions than the ones tested in development.

What the targets do:

- Only on **publish**. `dotnet build` never calls npm; in development `AddVite()` starts `npm run dev`
  (`pnpm run dev` with `.WithPnpm()`) when the app runs.
- Check that Node.js is installed, and fail with a clear message if not.
- Run `npm ci` when `node_modules` is missing (a clean CI checkout), then `npm run build`.
- Add every file under `wwwroot/build/` (including the hidden `.vite/` folder) to the publish output.
- Fail the publish if the manifest is missing, instead of shipping an app that renders a blank page.
- `-p:SkipViteBuild=true` skips npm and publishes an existing `wwwroot/build` (for pipelines that
  build the client in a separate step or container).
- With server-side rendering ([ssr.md](ssr.md)), also add the SSR bundle (`ssr/`, built by
  `vite build --ssr` as part of `npm run build`) to the publish output. These are the lines marked
  `SSR` in the snippet; leave them out when the app does not call `.WithSsr()`.

## The `.csproj` snippet

Paste this inside `<Project>` of the web project (the one that calls `AddInertia()`), next to the
`DefaultItemExcludes` line from [root-view-and-vite.md](root-view-and-vite.md):

```xml
  <!-- Build the Vite client during dotnet publish and ship wwwroot/build with the app. -->
  <PropertyGroup>
    <!-- Folder with package.json and vite.config; change it if the client lives in a subfolder. -->
    <ViteRoot>$(MSBuildProjectDirectory)/</ViteRoot>
    <!-- Relative to this project. Must match build.outDir in vite.config and ViteOptions.BuildDirectory. -->
    <ViteBuildDir>wwwroot/build/</ViteBuildDir>
    <!-- SSR: relative to this project. Must match the SSR build.outDir in vite.config and SsrOptions.BundlePath. -->
    <ViteSsrDir>ssr/</ViteSsrDir>
  </PropertyGroup>

  <ItemGroup>
    <!-- Build output is added by ViteIncludeBuildOutput; a stale copy must not be picked up by globbing. -->
    <Content Remove="$(ViteBuildDir)**" />
    <None Remove="$(ViteBuildDir)**" />
    <!-- SSR -->
    <Content Remove="$(ViteSsrDir)**" />
    <None Remove="$(ViteSsrDir)**" />
  </ItemGroup>

  <Target Name="ViteEnsureNode" Condition="'$(SkipViteBuild)' != 'true'">
    <Exec Command="node --version" ContinueOnError="true" StandardOutputImportance="low">
      <Output TaskParameter="ExitCode" PropertyName="NodeExitCode" />
    </Exec>
    <Error Condition="'$(NodeExitCode)' != '0'"
           Text="Node.js is required to build the client assets. Install it from https://nodejs.org, or pass -p:SkipViteBuild=true when the assets are built separately." />
  </Target>

  <Target Name="ViteInstall" DependsOnTargets="ViteEnsureNode"
          Condition="'$(SkipViteBuild)' != 'true' And !Exists('$(ViteRoot)node_modules')">
    <Exec Command="npm ci" WorkingDirectory="$(ViteRoot)" />
  </Target>

  <Target Name="ViteBuild" AfterTargets="ComputeFilesToPublish" DependsOnTargets="ViteEnsureNode;ViteInstall"
          Condition="'$(SkipViteBuild)' != 'true'">
    <Exec Command="npm run build" WorkingDirectory="$(ViteRoot)" />
  </Target>

  <Target Name="ViteIncludeBuildOutput" AfterTargets="ComputeFilesToPublish" DependsOnTargets="ViteBuild">
    <ItemGroup>
      <ViteBuildFiles Include="$(MSBuildProjectDirectory)/$(ViteBuildDir)**" />
      <ResolvedFileToPublish Include="@(ViteBuildFiles->'%(FullPath)')" Exclude="@(ResolvedFileToPublish)">
        <RelativePath>$(ViteBuildDir)%(ViteBuildFiles.RecursiveDir)%(ViteBuildFiles.Filename)%(ViteBuildFiles.Extension)</RelativePath>
        <CopyToPublishDirectory>PreserveNewest</CopyToPublishDirectory>
        <ExcludeFromSingleFile>true</ExcludeFromSingleFile>
      </ResolvedFileToPublish>
      <!-- SSR: the server-side rendering bundle, run with node next to the app. -->
      <ViteSsrFiles Include="$(MSBuildProjectDirectory)/$(ViteSsrDir)**" />
      <ResolvedFileToPublish Include="@(ViteSsrFiles->'%(FullPath)')" Exclude="@(ResolvedFileToPublish)">
        <RelativePath>$(ViteSsrDir)%(ViteSsrFiles.RecursiveDir)%(ViteSsrFiles.Filename)%(ViteSsrFiles.Extension)</RelativePath>
        <CopyToPublishDirectory>PreserveNewest</CopyToPublishDirectory>
        <ExcludeFromSingleFile>true</ExcludeFromSingleFile>
      </ResolvedFileToPublish>
    </ItemGroup>
    <Error Condition="!Exists('$(MSBuildProjectDirectory)/$(ViteBuildDir).vite/manifest.json')"
           Text="$(ViteBuildDir).vite/manifest.json is missing. Set build.manifest: true and build.outDir: '$(ViteBuildDir.TrimEnd('/'))' in vite.config. With -p:SkipViteBuild=true, run npm run build before publishing." />
  </Target>
```

Requirements this relies on, all part of the standard setup:

- `package.json` has a `"build": "vite build"` script, and `package-lock.json` is committed (`npm ci`
  refuses to run without it).
- `vite.config` has `build.manifest: true`, `build.outDir: 'wwwroot/build'` and `emptyOutDir: true`
  (so old hashed files are cleared), and `base: '/build/'` for builds.
- `wwwroot/build/` and `node_modules/` are in `.gitignore`.

### Adapting it

| Situation | Change |
|---|---|
| Client in a subfolder (e.g. `ClientApp/`) | `<ViteRoot>$(MSBuildProjectDirectory)/ClientApp/</ViteRoot>` and `build.outDir: '../wwwroot/build'` in vite.config; `ViteBuildDir` stays `wwwroot/build/`. Exclude `ClientApp/node_modules/**` in `DefaultItemExcludes`. |
| Other build folder (`ViteOptions.BuildDirectory = "dist"`) | `<ViteBuildDir>wwwroot/dist/</ViteBuildDir>`, `build.outDir: 'wwwroot/dist'`, `base: '/dist/'`. |
| pnpm (app uses `.WithPnpm()`) | Required, not optional: see [pnpm](#pnpm). |
| yarn | Replace `npm ci` with `yarn install --immutable` and `npm run build` with `yarn build`; set `vite.InstallCommand = "yarn install"` and `vite.DevServerCommand = "yarn dev"` in `AddVite(...)` so development matches. |
| Type checking should block a deploy | Make the build script `"tsc --noEmit && vite build"` (or `vue-tsc` / `svelte-check`). |

Put the snippet only in the web host project, never in class libraries it references. If several web
projects need it, move it into a `Vite.targets` file and `<Import Project="..\Vite.targets" />` it.

## pnpm

When development uses pnpm (`.WithPnpm()`), the deployment must use pnpm too. Make these changes to
the snippet:

1. Add a check that pnpm is installed, after `ViteEnsureNode`:

   ```xml
     <Target Name="ViteEnsurePnpm" DependsOnTargets="ViteEnsureNode" Condition="'$(SkipViteBuild)' != 'true'">
       <Exec Command="pnpm --version" ContinueOnError="true" StandardOutputImportance="low">
         <Output TaskParameter="ExitCode" PropertyName="PnpmExitCode" />
       </Exec>
       <Error Condition="'$(PnpmExitCode)' != '0'"
              Text="pnpm is required to build the client assets. Install it with 'npm install -g pnpm', or pass -p:SkipViteBuild=true when the assets are built separately." />
     </Target>
   ```

2. Replace the `ViteInstall` and `ViteBuild` targets:

   ```xml
     <Target Name="ViteInstall" DependsOnTargets="ViteEnsurePnpm"
             Condition="'$(SkipViteBuild)' != 'true' And !Exists('$(ViteRoot)node_modules')">
       <Exec Command="pnpm install --frozen-lockfile" WorkingDirectory="$(ViteRoot)" />
     </Target>

     <Target Name="ViteBuild" AfterTargets="ComputeFilesToPublish" DependsOnTargets="ViteEnsurePnpm;ViteInstall"
             Condition="'$(SkipViteBuild)' != 'true'">
       <Exec Command="pnpm run build" WorkingDirectory="$(ViteRoot)" />
     </Target>
   ```

3. In the `ViteIncludeBuildOutput` error text, say `pnpm run build` instead of `npm run build`.

Also:

- Commit `pnpm-lock.yaml` and delete any `package-lock.json` (`--frozen-lockfile` fails without an
  up-to-date `pnpm-lock.yaml`). Optionally pin the version with `"packageManager": "pnpm@<version>"`
  in `package.json`.
- In CI, install pnpm before `dotnet publish` (for GitHub Actions: `pnpm/action-setup` before
  `actions/setup-node` with `cache: pnpm`).
- In Docker, use the pnpm client stage below.

## Verifying

```bash
rm -rf wwwroot/build
dotnet publish -c Release -o ./publish
ls -a publish/wwwroot/build/.vite        # manifest.json must be there
cd publish && ASPNETCORE_ENVIRONMENT=Production dotnet <App>.dll
```

The page source must reference `/build/assets/main-<hash>.js`, not `localhost:5173`.

## Docker

With the targets in place a single stage that has both the .NET SDK and Node.js is enough. To keep
Node out of the SDK image, build the client in its own stage and skip the npm step:

```dockerfile
FROM node:24-alpine AS client
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
COPY --from=client /src/wwwroot/build ./wwwroot/build
# With SSR: COPY --from=client /src/ssr ./ssr
RUN dotnet publish -c Release -o /app -p:SkipViteBuild=true

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "App.dll"]
```

With pnpm (the app uses `.WithPnpm()`), the client stage becomes:

```dockerfile
FROM node:24-alpine AS client
WORKDIR /src
RUN npm install -g pnpm
COPY package.json pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile
COPY . .
RUN pnpm run build
```

Add `node_modules`, `bin`, `obj` and `wwwroot/build` (and `ssr` with SSR) to `.dockerignore`.

With SSR the runtime image needs Node.js to run `ssr/ssr.mjs`. The bundle is self-contained, so
`node_modules` is not needed. For example, install it into the ASP.NET image
(`RUN apt-get update && apt-get install -y --no-install-recommends nodejs`, check that the version
is 22 or later), or run the SSR server as its own container from a `node` image and set
`StartServer = false`, `EnsureBundleExists = false` and `Url` in `WithSsr(...)`.

## Runtime notes

- `app.UseStaticFiles()` (or `app.MapStaticAssets()`) must be in the pipeline to serve `/build/**`.
- With `.AddHtmlRootTemplate("app.html")`, the template must be published too:
  `<None Update="app.html" CopyToPublishDirectory="PreserveNewest" />`. Razor views are compiled in.
- The production environment must not be `Development`, or Flywheel points the page at the Vite dev
  server. Set `ViteOptions.UseDevServer = false` explicitly if the environment name is unusual.
- The asset version is a hash of the manifest, so open tabs do a full reload after each deploy.
- With SSR, the app starts `node ssr/ssr.mjs` itself and stops it on shutdown. Check the startup log
  for "The SSR server is ready", and check that the page source has `data-server-rendered="true"`.
