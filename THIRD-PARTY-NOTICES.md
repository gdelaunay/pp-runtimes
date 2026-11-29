# Third-party notices

Components redistributed with pp-runtimes. Dependencies used only to build or test the projects are not listed.

## Front end bundle

The canvas runtime front end (`canvas/frontend/react/dist/`, embedded in the `pp-canvas` binary) bundles npm packages under MIT, 0BSD, Apache-2.0 and MPL-2.0 OR Apache-2.0 licenses. Their notices are generated at build time in `dist/licenses.md` and served by the dev runtime at `/licenses.md`.

## microsoft/fluentui

https://github.com/microsoft/fluentui — the luminance anchor table (`reference/hue-snapping.json`) and its port (`Typing/BrandPalette.cs`, of `packages/react-components/theme-designer/src/{colors,utils}`), both maintained in the [`pp-canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas) and embedded in `Pp.Canvas.dll`, which the `pp-canvas` binary ships. MIT License, Copyright (c) Microsoft Corporation (text below).

## microsoft/fluentui-system-icons

https://github.com/microsoft/fluentui-system-icons — Color icons (`PaintBrush`, `Image`, `Toolbox`, `DesignIdeas`, `SearchVisual`) drawn in `canvas/frontend/react/public/ctrllib/modernCard/images/SampleCardHeaderImage*.svg`, from the `@fluentui/react-icons` package. MIT License, Copyright (c) 2020 Microsoft Corporation.

## Power Apps control catalog descriptions

`reference/controls.json` and `reference/app-screen.json` — one-line property descriptions (2,435 + 26), copied from the Power Apps control catalog (via pp-toolkit) for a future studio front end; maintained in the [`pp-canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas) and embedded in `Pp.Canvas.dll`. A copy of `controls.json` is kept in this repository (`canvas/reference/`), read only by the front end's conformance tests. The runtime itself does not read them here. Text © Microsoft Corporation, translated where in French. Not affiliated with or endorsed by Microsoft.

## Power Apps classic icons

`canvas/frontend/react/src/classic-icons.json` (and its source, `reference/icons-rendered.json` in the [`pp-canvas` library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas)) — the 180 classic `Icon` control pictograms, traced from the Power Apps web player. Artwork © Microsoft Corporation; no license is published for this set (the modern `Icon` control equivalents are Fluent, MIT). Reproduced solely to render apps the way the player does; not affiliated with or endorsed by Microsoft. Used for internal rendering only, never as this project's identity.

## BabylonJS/Assets

https://github.com/BabylonJS/Assets — `canvas/frontend/react/public/babylon/environmentSpecular.env`, the default lighting environment of Babylon.js, used by the `ViewIn3D` view. Creative Commons Attribution 4.0 International License (https://creativecommons.org/licenses/by/4.0/), unmodified.

## Unsplash images

`canvas/frontend/react/public/placeholders/abstract-*.webp`, placeholder images bundled in the front end, resized to 810×360; some are embedded in `public/ctrllib/modernCard/images/SampleCardImage*.svg`. Used under the Unsplash License (https://unsplash.com/license).

| File | Author | Source |
|---|---|---|
| `abstract-01.webp` | Sebastian Svenson | https://unsplash.com/photos/LpbyDENbQQg |
| `abstract-02.webp` | Milad Fakurian | https://unsplash.com/photos/PGdW_bHDbpI |
| `abstract-03.webp` | Nigel Hoare | https://unsplash.com/photos/cbEch2nTBp4 |
| `abstract-04.webp` | Milad Fakurian | https://unsplash.com/photos/bMSA5-tLFao |
| `abstract-05.webp` | Pawel Czerwinski | https://unsplash.com/photos/GFqo8rVmH30 |
| `abstract-06.webp` | Steve A Johnson | https://unsplash.com/photos/etqllC5kMHI |
| `abstract-07.webp` | SIMON LEE | https://unsplash.com/photos/fyZOY0HiF9A |
| `abstract-08.webp` | Shubham Dhage | https://unsplash.com/photos/Iw3iq3wukdg |
| `abstract-09.webp` | Vasilis Chatzopoulos | https://unsplash.com/photos/6lwyzronth8 |
| `abstract-10.webp` | Designerachit | https://unsplash.com/photos/Sd0tg9L6Qk0 |
| `abstract-11.webp` | Milad Fakurian | https://unsplash.com/photos/tUF--C9oOuE |
| `abstract-12.webp` | YUFEI LIN | https://unsplash.com/photos/gdZ8e1DgOJs |
| `abstract-13.webp` | Yue Ma | https://unsplash.com/photos/mQEjK67BCTA |
| `abstract-14.webp` | Milad Fakurian | https://unsplash.com/photos/rPdxh2xl2-E |

## .NET packages in the `pp-canvas` binary

The self-contained `pp-canvas` binary includes the following NuGet packages, all under the MIT License. It also ships the [`Pp.Canvas` engine library](https://forgejo.gdelaunay.fr/gdelaunay/pp-canvas) (MIT, same author).

### microsoft/Power-Fx (forked)

https://github.com/microsoft/Power-Fx — Pp.PowerFx.Core, Pp.PowerFx.Interpreter, Pp.PowerFx.Json, Microsoft.PowerFx.Transport.Attributes. The first three come from [gdelaunay/pp-power-fx](https://forgejo.gdelaunay.fr/gdelaunay/pp-power-fx), a fork of microsoft/Power-Fx 1.8.1 that publishes the members its consumers need; the upstream project and its MIT license (text below) apply to the rest.

### Azure/azure-sdk-for-net

https://github.com/Azure/azure-sdk-for-net — Azure.Identity, Azure.Core, System.ClientModel.

### AzureAD/microsoft-authentication-library-for-dotnet

https://github.com/AzureAD/microsoft-authentication-library-for-dotnet — Microsoft.Identity.Client, Microsoft.Identity.Client.Extensions.Msal.

### AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet

https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet — Microsoft.IdentityModel.Abstractions.

```
MIT License

Copyright (c) Microsoft Corporation.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### dotnet/runtime, dotnet/aspnetcore

https://github.com/dotnet/runtime, https://github.com/dotnet/aspnetcore — the .NET runtime and ASP.NET Core (self-contained binary), Microsoft.Bcl.AsyncInterfaces, System.Memory.Data, System.Security.Cryptography.ProtectedData. Their own third-party notices: https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT, https://github.com/dotnet/aspnetcore/blob/main/THIRD-PARTY-NOTICES.txt

```
MIT License

Copyright (c) .NET Foundation and Contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### aaubry/YamlDotNet

https://github.com/aaubry/YamlDotNet — YamlDotNet.

```
MIT License

Copyright (c) Antoine Aubry and contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
