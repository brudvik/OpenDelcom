# Third-party notices

OpenDelcom is © 2026 Kjell Arne Brudvik and released under the [MIT license](LICENSE).

The **OpenDelcom library** (`OpenDelcom.dll`, NuGet package `OpenDelcom`) and the **`delcom` CLI** contain no
third-party code. The self-contained downloads also include the .NET runtime. **OpenDelcom Studio** also uses the
components listed below. Each is the property of its authors and is used under the license shown.

| Component | Used by | License | Copyright |
|---|---|---|---|
| [.NET runtime](https://github.com/dotnet/runtime) | Self-contained CLI and Studio downloads | MIT | .NET Foundation and Contributors |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) (Avalonia, Avalonia.Desktop, .Themes.Fluent, .Skia, .HarfBuzz, .Win32, .X11, .FreeDesktop, .FreeDesktop.AtSpi, .Native, .Remote.Protocol, .Fonts.Inter) | Studio | MIT | © AvaloniaUI OÜ and contributors |
| [ANGLE](https://chromium.googlesource.com/angle/angle) (via Avalonia.Angle.Windows.Natives) | Studio (Windows) | BSD-3-Clause | © The ANGLE Project Authors |
| [Inter typeface](https://github.com/rsms/inter) (via Avalonia.Fonts.Inter) | Studio | SIL Open Font License 1.1 | © 2016 The Inter Project Authors |
| [SkiaSharp](https://github.com/mono/SkiaSharp) | Studio | MIT | © 2015–2016 Xamarin, Inc., © 2017 Microsoft Corporation |
| [Skia](https://skia.org/) (native, via SkiaSharp.NativeAssets) | Studio | BSD-3-Clause | © 2011 Google Inc. |
| [HarfBuzzSharp](https://github.com/mono/SkiaSharp) | Studio | MIT | © Microsoft Corporation |
| [HarfBuzz](https://github.com/harfbuzz/harfbuzz) (native, via HarfBuzzSharp.NativeAssets) | Studio | "Old MIT" (HarfBuzz license) | © HarfBuzz authors |
| [MicroCom.Runtime](https://github.com/kekekeks/MicroCom) | Studio | MIT | © Nikita Tsukanov |
| [Tmds.DBus.Protocol](https://github.com/tmds/Tmds.DBus) | Studio (Linux) | MIT | © Tom Deseyn |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | Studio | MIT | © .NET Foundation and Contributors |

Development-only dependencies (xUnit v3, Microsoft.Testing.Platform, DocFX, Avalonia.BuildServices) are not
included in any release download.

## Acknowledgements

The protocol notes in [docs/protocol.md](docs/protocol.md) were cross-checked against the open-source
[delcom904x](https://github.com/linville/delcom904x) project (ISC license, © Aaron Linville). OpenDelcom contains
no code from that project. "Delcom" is a trademark of Delcom Products Inc. OpenDelcom is not affiliated with
Delcom Products Inc.

The full .NET runtime third-party notices are at
<https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT>.

---

## License texts

### MIT License

Applies to: .NET runtime, Avalonia, SkiaSharp, HarfBuzzSharp, MicroCom.Runtime, Tmds.DBus.Protocol,
CommunityToolkit.Mvvm (with the copyright holders listed above).

```
Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated
documentation files (the "Software"), to deal in the Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and
to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions
of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO
THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF
CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS
IN THE SOFTWARE.
```

### BSD 3-Clause License

Applies to: Skia (© 2011 Google Inc.), ANGLE (© The ANGLE Project Authors).

```
Redistribution and use in source and binary forms, with or without modification, are permitted provided that
the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this list of conditions and the
   following disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the
   following disclaimer in the documentation and/or other materials provided with the distribution.
3. Neither the name of the copyright holder nor the names of its contributors may be used to endorse or promote
   products derived from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED
WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A
PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY
DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR
OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

### HarfBuzz license ("Old MIT")

```
Permission is hereby granted, without written agreement and without license or royalty fees, to use, copy,
modify, and distribute this software and its documentation for any purpose, provided that the above copyright
notice and the following two paragraphs appear in all copies of this software.

IN NO EVENT SHALL THE COPYRIGHT HOLDER BE LIABLE TO ANY PARTY FOR DIRECT, INDIRECT, SPECIAL, INCIDENTAL, OR
CONSEQUENTIAL DAMAGES ARISING OUT OF THE USE OF THIS SOFTWARE AND ITS DOCUMENTATION, EVEN IF THE COPYRIGHT
HOLDER HAS BEEN ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

THE COPYRIGHT HOLDER SPECIFICALLY DISCLAIMS ANY WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE. THE SOFTWARE PROVIDED HEREUNDER IS ON AN
"AS IS" BASIS, AND THE COPYRIGHT HOLDER HAS NO OBLIGATION TO PROVIDE MAINTENANCE, SUPPORT, UPDATES,
ENHANCEMENTS, OR MODIFICATIONS.
```

### SIL Open Font License, Version 1.1

Applies to: the Inter typeface (© 2016 The Inter Project Authors). The full license text, including the FAQ, is
at <https://openfontlicense.org>.

```
PREAMBLE
The goals of the Open Font License (OFL) are to stimulate worldwide development of collaborative font projects,
to support the font creation efforts of academic and linguistic communities, and to provide a free and open
framework in which fonts may be shared and improved in partnership with others.

The OFL allows the licensed fonts to be used, studied, modified and redistributed freely as long as they are not
sold by themselves. The fonts, including any derivative works, can be bundled, embedded, redistributed and/or
sold with any software provided that any reserved names are not used by derivative works. The fonts and
derivatives, however, cannot be released under any other type of license. The requirement for fonts to remain
under this license does not apply to any document created using the fonts or their derivatives.

DEFINITIONS
"Font Software" refers to the set of files released by the Copyright Holder(s) under this license and clearly
marked as such. This may include source files, build scripts and documentation.

"Reserved Font Name" refers to any names specified as such after the copyright statement(s).

"Original Version" refers to the collection of Font Software components as distributed by the Copyright
Holder(s).

"Modified Version" refers to any derivative made by adding to, deleting, or substituting -- in part or in
whole -- any of the components of the Original Version, by changing formats or by porting the Font Software to
a new environment.

"Author" refers to any designer, engineer, programmer, technical writer or other person who contributed to the
Font Software.

PERMISSION & CONDITIONS
Permission is hereby granted, free of charge, to any person obtaining a copy of the Font Software, to use,
study, copy, merge, embed, modify, redistribute, and sell modified and unmodified copies of the Font Software,
subject to the following conditions:

1) Neither the Font Software nor any of its individual components, in Original or Modified Versions, may be
sold by itself.

2) Original or Modified Versions of the Font Software may be bundled, redistributed and/or sold with any
software, provided that each copy contains the above copyright notice and this license. These can be included
either as stand-alone text files, human-readable headers or in the appropriate machine-readable metadata fields
within text or binary files as long as those fields can be easily viewed by the user.

3) No Modified Version of the Font Software may use the Reserved Font Name(s) unless explicit written
permission is granted by the corresponding Copyright Holder. This restriction only applies to the primary font
name as presented to the users.

4) The name(s) of the Copyright Holder(s) and the Author(s) of the Font Software shall not be used to promote,
endorse or advertise any Modified Version, except to acknowledge the contribution(s) of the Copyright Holder(s)
and the Author(s) or with their explicit written permission.

5) The Font Software, modified or unmodified, in part or in whole, must be distributed entirely under this
license, and must not be distributed under any other license. The requirement for fonts to remain under this
license does not apply to any document created using the Font Software.

TERMINATION
This license becomes null and void if any of the above conditions are not met.

DISCLAIMER
THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT
LIMITED TO ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF COPYRIGHT,
PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL THE COPYRIGHT HOLDER BE LIABLE FOR ANY CLAIM, DAMAGES OR
OTHER LIABILITY, INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL DAMAGES, WHETHER IN AN
ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR
FROM OTHER DEALINGS IN THE FONT SOFTWARE.
```
