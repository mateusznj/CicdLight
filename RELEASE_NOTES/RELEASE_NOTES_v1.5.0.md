# CicdLight v1.5.0

## 🇵🇱 Polski

Wersja 1.5.0 pokazuje więcej informacji o wydaniach (releases) z Azure DevOps: kiedy ostatnio był deploy oraz stan poszczególnych środowisk.

### Najważniejsze zmiany

- **Czas ostatniego deployu:** przy każdym wydaniu widać teraz, ile czasu minęło od ostatniego wdrożenia (np. „3 h temu”), tak jak przy buildach.
- **Pasek środowisk:** pod nazwą wydania widoczny jest segmentowany pasek – jeden segment na środowisko. Zielony oznacza udany deploy, żółty częściowo udany, czerwony błąd, niebieski wdrożenie w toku, a przygaszony szary brak deployu. Po najechaniu na segment zobaczysz nazwę środowiska.
- **Spójne końce linii w repozytorium:** dodano `.editorconfig` wymuszający CRLF i UTF-8, co kończy ostrzeżenia Visual Studio o niespójnych końcach linii.

### Instalacja

Pobierz instalator Windows (x64 lub ARM64) z sekcji **Assets** na stronie [CicdLight v1.5.0](https://github.com/mateusznj/CicdLight/releases/tag/v1.5.0). Instalator aktualizuje wcześniejsze wersje.

## 🇬🇧 English

Version 1.5.0 shows more information about Azure DevOps releases: when the last deployment happened and the state of each environment.

### Highlights

- **Last deployment time:** each release now shows how long ago it was last deployed (for example "3 h ago"), just like builds do.
- **Environment progress bar:** a segmented bar under the release name shows one segment per environment. Green means a successful deployment, yellow partially succeeded, red failed, blue in progress, and dimmed gray not deployed. Hover a segment to see the environment name.
- **Consistent line endings in the repository:** an `.editorconfig` now enforces CRLF and UTF-8, which stops Visual Studio's inconsistent line endings warnings.

### Installation

Download the Windows installer (x64 or ARM64) from the **Assets** section on the [CicdLight v1.5.0 release page](https://github.com/mateusznj/CicdLight/releases/tag/v1.5.0). The installer upgrades earlier versions.
