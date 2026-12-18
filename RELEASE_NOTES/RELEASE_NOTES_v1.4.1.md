# CicdLight v1.4.1

## 🇵🇱 Polski

Wersja 1.4.1 naprawia oznaczanie buildów i wydań zakończonych z ostrzeżeniem: nie są już pokazywane jako błędy.

### Najważniejsze zmiany

- **Build z ostrzeżeniem to nie błąd:** build lub wydanie Azure DevOps zakończone statusem „częściowo zakończone pomyślnie” (`partiallySucceeded`) było traktowane jak niepowodzenie. Teraz ma osobny stan ostrzeżenia.
- **Żółta ikona w zasobniku:** build lub wydanie z ostrzeżeniem ustawia żółtą ikonę zamiast czerwonej. Niepowodzenie i trwający build nadal mają wyższy priorytet.
- **Ikona ostrzeżenia na listach:** w popupie i dashboardzie takie pozycje mają żółtą ikonę ostrzeżenia zamiast czerwonej ikony błędu.
- **Liczniki i powiadomienia:** build z ostrzeżeniem nie jest wliczany do liczby niepowodzeń w tooltipie, popupie i dashboardzie i nie wywołuje powiadomienia „build nie powiódł się”.

### Instalacja

Pobierz instalator Windows x64 z sekcji **Assets** na stronie [CicdLight v1.4.1](https://github.com/mateusznj/CicdLight/releases/tag/v1.4.1). Instalator aktualizuje wcześniejsze wersje.

## 🇬🇧 English

Version 1.4.1 fixes how builds and releases that finish with a warning are reported: they are no longer shown as failures.

### Highlights

- **A build with a warning is not a failure:** an Azure DevOps build or release that ends as "partially succeeded" (`partiallySucceeded`) used to be treated as failed. It now has its own warning state.
- **Yellow tray icon:** a build or release with a warning turns the tray icon yellow instead of red. A failure and a running build still take priority.
- **Warning icon in lists:** in the popup and the dashboard such items get a yellow warning icon instead of the red failure icon.
- **Counters and notifications:** a build with a warning is no longer counted as a failure in the tooltip, popup and dashboard, and no longer triggers a "build failed" notification.

### Installation

Download the Windows x64 installer from the **Assets** section on the [CicdLight v1.4.1 release page](https://github.com/mateusznj/CicdLight/releases/tag/v1.4.1). The installer upgrades earlier versions.
