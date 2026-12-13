# AgroHarita Community · v0.9.0-beta.2 (release candidate)

> Until beta.2 is published, the direct downloads below refer to the published beta.1; check [Releases](https://github.com/modern-khan/AgroHarita-Community/releases) for the matching version.

[Türkçe](README.md) · **English** · [Windows download](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHaritaAnkara-Windows-x64.zip) · [User guide in Turkish](Kullanim.md) · [Data sources](data/Kaynaklar.md)

Compare **37 crops** at a location in Ankara Province, Türkiye. Explore how temperature, water availability, soil pH and slope affect the rankings. Switch between rainfed, irrigated and greenhouse scenarios without moving the selected point. The desktop app runs offline on Windows.

> **All 25 districts of Ankara are included.** Run **AcikVeri.bat** to explore the province offline. Copernicus elevation supplies the local D8 flow model. ISRIC SoilGrids supplies four soil properties. The separate [OpenStreetMap](https://www.openstreetmap.org/copyright) boundary is provided under ODbL 1.0. See the [data guide](docs/VERI_ERISIMI.md) and [layer credits](open-data/CREDITS.md).

![The synthetic demo showing crop colours, a selected location, a runoff path and the top six candidates](docs/preview.png)

*Colours identify the leading crop. Stripes indicate ties. Dots flag a narrow lead or a ranking sensitive to small changes in soil pH.*

## Get started

Use **Windows 10 or 11 x64** with **.NET Framework 4.8**. The interface is in Turkish. The demo and a prepared dataset work without Python or an API key.

| Goal | Steps |
| --- | --- |
| Try the compiled app | [Download the Windows x64 ZIP](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHaritaAnkara-Windows-x64.zip) (about 736 MB). [Verify its SHA-256 checksum](docs/INDIRME.md), extract the entire archive into a writable folder and run **AcikVeri.bat**. |
| Run from source | Clone the repository or extract **Code → Download ZIP**. Run **acikveri.bat** in the project folder. It builds the app with the Windows C# compiler and launches the province map. |
| Load an external dataset | Run **Ankara.bat**. When prompted, select the folder containing `grids.json` and `terrain.bin`. See the [dataset layout and preparation notes](docs/VERI.md) in Turkish. |

The [beta release](https://github.com/modern-khan/AgroHarita-Community/releases/tag/v0.9.0-beta.1) includes the Windows package, [matching source code](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/AgroHarita-Source.zip) and [checksums](https://github.com/modern-khan/AgroHarita-Community/releases/download/v0.9.0-beta.1/SHA256SUMS.txt). No GitHub account is required. Run **Baslat.bat** for other launch options.

You can also pass a data folder directly. For adjacent project folders, run `.\ankara.bat "..\AgroHaritaAnkara\data"` in PowerShell. To reuse the same folder, set the `AGROHARITA_DATA` environment variable to its path.

## Compare your first two scenarios

1. In the demo, click **Dağyaka**. Choose **Ürün renkleri** (crop colours), enable **Sulu tarım** (irrigation) and click a location.
2. Open **Nokta** (point) and check **Kısıt** (limiting factor). Turn irrigation off. Compare the rankings and the share of crop water demand met at the same point.
3. Choose a month under **Dönem** (period). **Yıllık grafikler** opens the annual charts. **Don haritası** maps the frequency of outdoor temperatures reaching a frost threshold.
4. Open **Sera senaryosu** to adjust the greenhouse temperature offset and light transmission. **3B parsel** shows how a single storm routes runoff across an outdoor plot and its roofs.

In the real dataset, the Dağyaka marker falls on a cell classified as built-up in 2021. Choose **Yakındaki tarlayı göster** to select a nearby cropland cell. Built-up cells and permanent water receive no score.

## Interpret the results

| Indicator | Meaning |
| --- | --- |
| **Suitability · 0–100** | The score is 100 times the lowest of four component values between 0 and 1 for temperature, water, pH and slope. The point panel lists up to six active crops scoring at least 35. **Tüm puanları karşılaştır** includes active crops below that threshold. |
| **ET %** | Share of seasonal crop water demand met. Full irrigation assumes sufficient water is available. |
| **Yield · kg/da** | Kilograms per decare (1,000 m²). Supply a local yield attainable without water stress for the same crop, site, season and production system. The app withholds this estimate under critical constraints or a water deficit above 50%. |
| **Frost frequency** | In the Ankara dataset, the fraction of years in 1991–2020 with at least one day at or below the selected outdoor threshold during the chosen period. Crop damage and indoor frost require separate assessment. |

The water response uses `Ya/Ym = 1 − Ky × (1 − ETa/ETm)`, limited to the interval 0–1. The greenhouse scenario excludes direct rainfall and starts with a +2 °C offset and 80% light transmission. The app reports transmitted radiation separately. A greenhouse yield estimate requires its own local reference.

**Model limits** · Use scores for initial screening. They do not predict harvests or probabilities of success. The model has yet to be validated against independent plot harvests. Terrain is about 30 m, climate about 1 km, and frost and historical soil moisture about 9 km. The 1 m² plot display interpolates terrain. The separate 35 mm storm experiment leaves the provincial ranking map unchanged.

[Methods and assumptions](Kullanim.md) · [Layer provenance](data/Kaynaklar.md) · [Crop parameters](data/crops_tr.json)

## Build and test

Close the app before running these commands in PowerShell from the repository root. The example data path assumes the two project folders are adjacent.

| Command | Result |
| --- | --- |
| `.\build.bat` | Builds the app and prepares Ankara and synthetic data in `bin\`. |
| `.\test.bat` | Tests the catalogue, coordinates, maps, rankings, frost, water balance and plot calculations. |
| `.\test.bat "..\AgroHaritaAnkara\data"` | Also checks 20,000 cropland cells and reference locations in the real dataset. |
| `.\tools\package.ps1` | Builds and tests the app, creates a portable ZIP in `dist\`, checks its file list and tests the extracted copy. |

The [Windows workflow](.github/workflows/windows.yml) runs on pushes and pull requests. Successful pushes to `main` and manual runs on `main` also upload the portable app. Tests cover 25 district locations and 20,000 agricultural cells. See [Contributing](CONTRIBUTING.md) in Turkish.

**Historical ties (before secondary ranking)** · In a [local test](tools/ProductResultsCheck.cs) of 20,000 cells, wheat and triticale shared first place in 16,807 cells under rainfed outdoor conditions. This count applies only to the test sample and its default settings. Check the limiting factors for both crops when scores are tied.

## Local files and licensing

- Back up `crops.local.json` next to the executable before replacing the app folder. Automated tests use the bundled catalogue.
- Saved `.agroparsel` files may contain coordinates, building layouts and measurements. Keep them and the roughly 1.37 GB legacy Ankara dataset out of Git. Remove private locations from screenshots before reporting issues.
- Community Edition project-owned software is offered under the [GNU AGPL v3](LICENSE) (AGPL-3.0-only). Preserve the [NOTICE](NOTICE) and applicable third-party terms. See the [source records](data/Kaynaklar.md) for individual data terms. [CDLA Permissive 2.0](data/CDLA-Permissive-2.0.txt) covers the Microsoft building data.

## Release candidate

The Community edition includes coupled plot light/water scenarios, validation CSV, Monte Carlo, secondary crop ranking, weather CSV, GDD/root growth, hydraulic soil, Sentinel-2 indices and province-specific data package support. These are experimental; real provinces and Sentinel scenes have not been independently validated. [Release notes](CHANGELOG.md) · [Privacy](PRIVACY.md) · [Security](SECURITY.md) · [Rights and data terms](NOTICE.md) · [Release checklist](docs/YAYIN_KONTROL.md). Community is AGPL-3.0-only; download matching corresponding source (AgroHarita-Source.zip) without charge from the release. See [licensing strategy](docs/LICENSING.md). Download only authorised builds; the legacy EOX and HydroSHEDS pack is separate.

## Beta.2 changes

The bundled Ankara open data and AcikVeri.bat launcher are retained. Optional annual-crop dynamic GDD/root/Kc in the main map, nonlinear microplot light response, greenhouse ET transmission, cancellable rainfall–PET correlated Monte Carlo, per-crop conditional error and coverage, and a bounded microplot cache are included. Fixed-calendar mode remains the default and is retained for perennials. Incomplete thermal maturity suppresses absolute yield. Open **Su, kg/da ve hassas dönemde don → Sezon ve referans → Dinamik GDD / kök / Kc → Ayarları uygula** to switch modes. The **Veri paketleri** manager supports external local folders or a rights-reviewed core ZIP with a trusted SHA-256 digest; bundled Ankara needs no separate download. Pin a point and use **Analiz CSV dışa aktar** for seasonal data. All coefficients are uncalibrated scenarios. Commercial tools are not distributed. See [scientific methods](docs/BILIMSEL_GELISTIRME.md) and the [user guide](Kullanim.md).
