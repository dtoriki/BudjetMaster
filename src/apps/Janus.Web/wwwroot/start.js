// Переводы загружаются все сразу, а не только для языка запуска: язык можно сменить без перезагрузки страницы.
Blazor.start({
    configureRuntime: runtime => runtime.withConfig({ loadAllSatelliteResources: true }),
});
