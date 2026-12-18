# CicdLight v1.4.2

## 🇵🇱 Polski

Wersja 1.4.2 naprawia brakujące wydania (releases) z Azure DevOps na liście pipeline'ów.

### Najważniejsze zmiany

- **Wszystkie definicje wydań są widoczne:** aplikacja pobierała tylko 200 ostatnich wdrożeń z całego projektu, więc definicje wdrażane rzadziej (np. produkcyjne) znikały z listy. Teraz najpierw pobierana jest lista wszystkich definicji wydań, a następnie ostatnie wdrożenia każdej z nich.
- **Porządek w informacjach o wydaniu:** pliki `RELEASE_NOTES_vX.Y.Z.md` zostały przeniesione do folderu `RELEASE_NOTES`. Workflow publikujący wydanie reaguje teraz na zmiany w tym folderze i ignoruje przeniesione pliki.

### Instalacja

Pobierz instalator Windows x64 z sekcji **Assets** na stronie [CicdLight v1.4.2](https://github.com/mateusznj/CicdLight/releases/tag/v1.4.2). Instalator aktualizuje wcześniejsze wersje.

## 🇬🇧 English

Version 1.4.2 fixes Azure DevOps releases missing from the pipeline list.

### Highlights

- **All release definitions are visible:** the app only fetched the latest 200 deployments across the whole project, so definitions that deploy less often (for example production) disappeared from the list. It now fetches the list of all release definitions first, and then the latest deployments of each of them.
- **Tidier release notes:** the `RELEASE_NOTES_vX.Y.Z.md` files have been moved to the `RELEASE_NOTES` folder. The release workflow now reacts to changes in that folder and ignores moved files.

### Installation

Download the Windows x64 installer from the **Assets** section on the [CicdLight v1.4.2 release page](https://github.com/mateusznj/CicdLight/releases/tag/v1.4.2). The installer upgrades earlier versions.
