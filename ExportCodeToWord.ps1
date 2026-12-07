param (
    [string]$directoryPath,
    [string]$Encoding = "UTF8"  # можно указать: UTF8, Default, Windows-1251 и др.
    # [string]$Encoding = "Windows-1251"
)

# Если путь не задан, используем текущую директорию
$directoryPath = if ([string]::IsNullOrWhiteSpace($directoryPath)) { $PWD.Path } else { $directoryPath }

# Название проекта
$projectName = Split-Path -Path $directoryPath -Leaf
$outputWordFile = "Исходные коды $projectName.docx"

# Популярные кодировки:
# UTF8              - Юникод без BOM (по умолчанию)
# UTF8BOM           - UTF-8 с BOM
# Unicode           - UTF-16 LE
# BigEndianUnicode  - UTF-16 BE
# ASCII             - Только ASCII-символы (0–127)
# Default           - Системная кодировка Windows (обычно Windows-1251)
# OEM               - Кодировка консоли (например, 866)
# Windows-1251      - Русская ANSI

# Расширения файлов
$allowedExtensions = @(
    ".cs", ".js", ".jsx", ".ts", ".tsx", ".vue", ".html", ".css", ".scss",
    ".java", ".kt", ".py", ".php", ".rb", ".go", ".rs", ".swift",
    ".dart", ".m", ".h", ".cpp", ".c", ".sh", ".sql", ".pl", ".lua",
    ".razor", ".cshtml", ".vbhtml", ".aspx", ".ascx", ".ashx", ".asmx",
    ".axd", ".config", ".json", ".xml", ".resx", ".xaml", ".yaml", ".ipynb"
    # , ".svelte", ".coffee", ".r", ".jl", ".twig", ".hbs", ".ejs", ".mustache", ".njk", ".toml", ".ini", ".cfg", ".mk", ".make", ".gradle", ".tsv"
)

# Исключаемые папки и файлы
$excludedFolders = @(
    ".idea", ".vscode", ".classpath", ".settings", ".metadata", ".angular", ".cache",
    ".expo", ".android", ".xcode", ".vsconfig", ".pytest_cache", "__pycache__", ".mypy_cache",
    ".gradle",
    "bin", "obj", "bld", "out", "build", "buildSrc", "dist", "target", "output", "outputs",
    "intermediates", "generated", "debug", "release", "snapshot", "Snapshots",
    "node_modules", ".npm", ".yarn", ".parcel-cache", ".turbo", ".next", "coverage", "storybook-static",
    ".dart_tool", ".flutter-plugins", ".flutter-plugins-dependencies", ".pub-cache", ".packages",
    ".cxx", "caches", "kotlin", ".externalNativeBuild",
    "Pods", "DerivedData", ".xcworkspace", ".xcodeproj",
    ".ipynb_checkpoints", ".venv", "env", "venv", "pip-wheel-metadata",
    ".tensorboard", "wandb", "mlruns", "checkpoints", "experiments", "runs", ".dvc",
    "Uploads", "Reports", "logs", "log", "logfiles", "test-output", "reports", "docs/_build", "doc/_build",
    ".github", ".gitlab", ".circleci", ".azure-pipelines", ".travis", ".husky",
    ".vs", "Migrations", "ClientBin", "publish", "AppPackages", "BundleArtifacts",
    "MigrationBackup", "localhistory", "healthchecksdb", "Debug", "DebugPublic",
    "Release", "Releases", "x64", "x86", "Win32", "ARM", "ARM64", "Log", "Logs",
    "Generated Files", "TestResult", "BuildLog", "BenchmarkDotNet.Artifacts", "artifacts",
    "__tests__", "__mocks__", "__snapshots__", ".tmp", "tmp", "temp", ".temp", "sandbox", ".history",
    "code", "codes", "codes2", "codes3", "garbage2", "rc"
)

$excludedFiles = @(
    "package-lock.json", "yarn.lock", "pnpm-lock.yaml", "bun.lockb", "composer.lock", "poetry.lock", 
    "Cargo.lock", "Pipfile.lock", "pubspec.lock", "README.md", "README.txt", "LICENSE", "LICENSE.md", 
    "CHANGELOG.md", "CONTRIBUTING.md", "environment.yaml", "conda.yaml", "requirements.txt", "Pipfile", 
    ".eslintrc.json", ".prettierrc.json", ".stylelintrc.json", ".babelrc.json", "tsconfig.json", 
    "angular.json", "workspace.json", "nx.json", "ExportCodeToWord.ps1")


# Проверка установки Microsoft Word
try {
    $word = New-Object -ComObject "Word.Application" -ErrorAction Stop
}
catch {
    Write-Host "Microsoft Word не установлен или библиотека недоступна."
    exit
}

# Создание и заполнение Word-файла
$word.Visible = $false
$doc = $word.Documents.Add()
$selection = $word.Selection

# Форматирование
$selection.Font.Name = "Times New Roman"
$selection.Font.Size = 10
$selection.ParagraphFormat.SpaceBefore = 0
$selection.ParagraphFormat.SpaceAfter = 0
$selection.ParagraphFormat.LineSpacing = 12

# Функция для получения структуры проекта
function Get-ProjectStructure($path, $indent = "") {
    $items = Get-ChildItem -Path $path -Force | Where-Object {
        $_.Name -notin $excludedFolders -and $_.Attributes -ne 'Hidden'
    }

    foreach ($item in $items) {
        if ($item.PSIsContainer) {
            $selection.Font.Bold = $true
            $selection.TypeText("$indent- $($item.Name)`n")
            $selection.Font.Bold = $false
            Get-ProjectStructure $item.FullName ($indent + "  ")
        }
        elseif (-not $item.PSIsContainer -and ($allowedExtensions -contains $item.Extension)) {
            $selection.TypeText("$indent- $($item.Name)`n")
        }
    }
}

# Вывод структуры проекта
$selection.TypeText("==== Структура проекта ====`n")
Get-ProjectStructure $directoryPath
$selection.TypeText("`n")

# Вывод списка файлов с содержимым
$selection.TypeText("==== Исходный код файлов ====`n")

$files = Get-ChildItem -Path $directoryPath -Recurse -File | Where-Object {
    ($allowedExtensions -contains $_.Extension) -and
    ($excludedFiles -notcontains $_.Name) -and
    (-not ($_.FullName -match "\\($($excludedFolders -join '|'))(\\|$)"))
}

$total = $files.Count
$counter = 0

foreach ($file in $files) {
    $counter++
    $progress = [math]::Round(($counter / $total) * 100)
    Write-Progress -Activity "Обработка файлов" -Status "$counter из $total" -PercentComplete $progress

    # Получаем относительный путь
    $relativePath = $file.FullName.Substring($directoryPath.Length).TrimStart("\\")

    # Название файла жирным
    $selection.Font.Bold = $true
    $selection.TypeText("==== $relativePath ====`n")
    $selection.Font.Bold = $false

    try {
        # Используем StreamReader для Windows-1251 и других
        if ($Encoding -eq "Windows-1251") {
            $enc = [System.Text.Encoding]::GetEncoding("windows-1251")
            $reader = New-Object System.IO.StreamReader($file.FullName, $enc)
            $content = $reader.ReadToEnd()
            $reader.Close()
        }
        else {
            $content = Get-Content -LiteralPath $file.FullName -Raw -Encoding $Encoding
        }
    }
    catch {
        Write-Warning "Не удалось прочитать файл '$($file.FullName)' с кодировкой '$Encoding'. Пропускается."
        continue
    }

    $selection.TypeText($content + "`n")
}

# Сохраняем и закрываем
$doc.SaveAs([System.IO.Path]::Combine($PWD.Path, $outputWordFile))
$doc.Close()
$word.Quit()

Write-Host "Файл '$outputWordFile' успешно создан!"
