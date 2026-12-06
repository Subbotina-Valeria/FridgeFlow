# Проверка FridgeFlow перед публикацией

Распакуй архив в новую папку `FridgeFlow` так, чтобы README.md и папки FridgeFlow.Core, FridgeFlow.Desktop, FridgeFlow.Tests находились прямо в ней. Не заменяй исходную курсовую.

В PowerShell из этой папки:

```powershell
dotnet --list-sdks
dotnet build FridgeFlow.Desktop/FridgeFlow.Desktop.csproj
dotnet run --project FridgeFlow.Tests/FridgeFlow.Tests.csproj --configuration Release
```

Если SDK 10.0 не установлен, установи .NET 10 SDK для Windows с официального сайта Microsoft: https://dotnet.microsoft.com/download/dotnet/10.0 .

Для проверки интерфейса в отдельной временной папке JSON:

```powershell
$env:FRIDGEFLOW_DATA_DIR = Join-Path $env:TEMP ("FridgeFlow-demo-" + [guid]::NewGuid().ToString("N"))
dotnet run --project FridgeFlow.Desktop/FridgeFlow.Desktop.csproj
```

Проверь: главную, добавление/изменение/удаление продукта, предупреждения о сроках, пользовательский рецепт, приготовление с достаточными продуктами, отказ при нехватке, списки покупок, историю и настройки. Просроченный продукт должен быть виден в предупреждениях, но не учитываться при подборе и приготовлении. После закрытия окна можно выполнить `Remove-Item Env:FRIDGEFLOW_DATA_DIR` (возвращает стандартный путь данных в этом терминале, не удаляет файлы).

В этой среде .NET SDK отсутствует; сборку и 17 проверок запустить не удалось. Не публикуй до успешного запуска и проверки тестов. Скриншоты в README сделаны до рефакторинга, а баннер содержит реальный скриншот. При необходимости обнови изображения после запуска. Перед публичной публикацией проверь, что имеешь право размещать исходные графические ресурсы и фотографии, видимые на скриншотах.
