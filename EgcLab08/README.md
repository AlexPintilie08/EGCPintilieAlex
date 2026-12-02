# Laboratorul 08 EGC — Midnight Boulevard

Proiectul folosește șablonul oficial, C# / .NET 8, OpenTK 4.9.4, OpenGL 3.3 Core și GLSL 330. Include scena demonstrativă a laboratorului și Varianta A: o stradă europeană nocturnă construită procedural.

## Compilare și rulare

Din rădăcina repository-ului:

```sh
dotnet restore EgcLab08/EgcLab08.csproj
dotnet build EgcLab08/EgcLab08.csproj -c Debug
dotnet build EgcLab08/EgcLab08.csproj -c Release
dotnet run --project EgcLab08/EgcLab08.csproj
```

La pornire se deschide scena laboratorului. Apasă `Tab` pentru „Midnight Boulevard”.

## Comenzi

| Tastă / mouse | Efect |
|---|---|
| `Tab` | Schimbă scena |
| `H` | Afișează ajutorul scenei curente |
| `I` | Afișează starea și parametrii |
| `Esc` | Închide aplicația |
| Clic stânga + mișcare | Rotește camera |
| Rotița mouse-ului | Zoom |
| `Home` | Resetează camera |
| `V` | Comută afișarea normalelor |
| `F` | Comută wireframe |
| `P` | Pauză / continuare timp de joc |
| `[` / `]` | Încetinește / accelerează timpul |
| `N` | Revine la viteza normală a timpului |
| `R` | Reîncarcă shader-ele |
| `B` | Phong / Blinn–Phong |
| `G` — scena laboratorului | Comută atenuarea luminii punctiforme |
| `L` | VSync pornit / oprit |
| Săgeți `↑` / `↓`, `←` / `→` | Selectează parametrul și îi schimbă valoarea; `Shift` reglează fin |
| `Backspace` | Resetează parametrul selectat |
| `K` — scena laboratorului | Pornește / oprește orbita luminii punctiforme |
| `M` — scena laboratorului | Comparație / Gouraud / Phong |
| `T` — scena laboratorului | Schimbă rezoluția sferelor |
| `O` — scena laboratorului | Suprafață netedă / fațetată |
| `Q` — Midnight Boulevard | Aprinde / stinge felinarele succesiv |
| `E` — Midnight Boulevard | Aprinde / stinge gradual ferestrele |
| `J` — Midnight Boulevard | Pornește / oprește gradual lanterna camerei |

## Implementarea laboratorului P1–P6

- **P1 — ambientală și Lambert difuză (`Shaders/lit.vert`)**: `uKa * base` rămâne și pe partea din umbră; difuza este `uKd * max(dot(N,L),0) * base * uLightColor`. Fără `max`, produsul negativ scade lumina și dă valori greșite pe partea umbrită; inversarea lui `L` inversează partea luminată. Poziția, normala și lumina sunt în world space.
- **P2 — matricea normalelor (`Scene.NormalMatrix`)**: din partea 3×3 a modelului se calculează în C# `transpose(inverse(model3x3))`, o dată pentru fiecare obiect la desenare. Pentru matrice singulară sau aproape singulară se folosește un rezultat finit de rezervă; o transformare singulară nu are o normală matematică unică. Matricea model obișnuită este suficientă pentru rotație și scalare uniformă: inversea transpusă diferă doar printr-un factor uniform eliminat la normalizare. Scalarea neuniformă și forfecarea necesită matricea normalelor.
- **P3 — speculară Gouraud (`Shaders/lit.vert`)**: reflexia depinde de `uViewPos`, este albă pentru dielectrici și se calculează numai când `dot(N,L) > 0`. Pentru sfera cu puține fețe, vârfurile pot rata pata speculară îngustă; interpolarea culorii nu o poate reconstitui.
- **P4 — Phong (`Shaders/phong.frag`)**: poziția și normala interpolate sunt evaluate per fragment; normala este renormalizată înainte de difuză și speculară. Fără normalizare, interpolarea micșorează lungimea vectorului și subestimează produsele scalare, ceea ce întunecă și deformează iluminarea.
- **P5 — normale din triunghiuri (`Mesh.ComputeNormals`)**: produsul vectorial ne-normalizat este acumulat la vârfurile triunghiului, deci contribuția este ponderată cu aria; apoi suma este normalizată. Fețele degenerate sunt ignorate, iar rezultatul zero primește fallback finit. `ComputeNormals` actualizează VBO-ul prin `UpdateVertices`, care incrementează versiunea folosită de cache-ul segmentelor normale. Cubul cu 8 vârfuri are muchii netezite deoarece colțurile comune fac media normalelor fețelor; pentru muchii tari trebuie separate vârfurile pe fețe.
- **P6 — Blinn–Phong și atenuare (`Shaders/phong.frag`)**: `H = normalize(L+V)`, exponentul este `4 * uShininess`, iar atenuarea `1/(kc+kl*d+kq*d²)` afectează difuza și speculara. Ambientul nu se atenuează: reprezintă lumina indirectă aproximată, nu contribuția unei surse punctiforme individuale. Sumele aproape nule și numitorul sunt protejate.

## Scena Midnight Boulevard

`Teme/MidnightBoulevardScene.cs` construiește strada, trotuarele, clădirile cu acoperișuri și ferestre, patru felinare cu geometrie proprie, mobilierul, vegetația și fântâna centrală. Mesh-urile statice sunt grupate după material pentru a evita obiecte GPU per piesă repetată. Discul apei rămâne un obiect separat cu scalare neuniformă, astfel matricea normalelor este folosită explicit și în scena temei. Suprafața folosește materiale distincte pentru asfalt umed, piatră, tencuială, acoperiș, metal vopsit și bronz lustruit, lemn, apă și sticlă emisivă.

Shader-ul `night.frag` combină ambientul albastru, luna direcțională, patru lumini punctiforme cu atenuare și spot-ul camerei cu con neted. Becurile și ferestrele au emisie separată. Felinarele, ferestrele și spot-ul folosesc Tween și timpul de joc; pâlpâirea fiecărui felinar are fază și frecvență proprii. `sky.frag` desenează procedural gradientul nocturn, luna, haloul și stelele. Culorile liniare sunt mapate moderat și codate sRGB în shader.

Parametrii temei reglabili cu săgețile: intensitatea lunii, felinarelor, spot-ului și ferestrelor, unghiul spot-ului, lumina ambientală, ceața și umezeala asfaltului. `H` listează și comenzile scenei, iar `I` include valorile reale.

Specularul asfaltului sugerează reflexii ale surselor; nu este reflexie geometrică sau ray tracing. Nu sunt implementate umbre, bloom sau anti-aliasing suplimentar.

## Limită de verificare

Codul a fost revizuit static. Compilarea, rularea și verificarea shader-elor GLSL în context OpenGL nu au fost efectuate în această etapă.
