# Meeting Protocol App

Десктопное приложение (WinUI 3, .NET 8) для автоматической расшифровки записей встреч и формирования протокола: распознавание речи через Whisper, анализ текста локальной LLM через Ollama, хранение в PostgreSQL, экспорт в DOCX/Markdown.

## Возможности

- Импорт аудио-/видеозаписи встречи и извлечение моно-дорожки 16 кГц (FFmpeg)
- Распознавание речи с таймкодами сегментов (Whisper.net, ggml-модели)
- Чанкирование транскрипта с перекрытием для сохранения контекста
- LLM-анализ: темы, решения, поручения, итоговое резюме (Ollama)
- Дедупликация результатов анализа
- Сохранение встреч, сегментов и протокола в PostgreSQL (EF Core)
- Экспорт протокола в `.docx` (OpenXML) и `.md` с атомарной записью файла
- Отмена обработки, логирование этапов, частичное сохранение данных при ошибке

## Архитектура

```
MeetingProtocolApp.sln
├── src/MeetingProtocol.Core           # Домен, интерфейсы, бизнес-логика (без внешних зависимостей)
│   ├── Domain/                        # Meeting, TranscriptSegment, ProtocolTopic, ActionItem, ...
│   ├── Application/                   # MeetingProcessingService (оркестрация), TranscriptChunker
│   ├── Interfaces/                    # IMeetingRepository, ISpeechRecognitionService, ILlmProtocolService, ...
|   |── Models/                        # ProtocolModels(ChunkAnalysis, TopicDto...)
├── src/MeetingProtocol.Infrastructure # Реализации: EF Core + PostgreSQL, Whisper.net, FFmpeg, Ollama, экспортеры
├── src/MeetingProtocolApp             # WinUI 3 UI (MainWindow), DI, конфигурация
└── tests/MeetingProtocol.Tests        # xUnit: юнит-тесты чанкера и инфраструктуры
```

Взаимодействие UI и бекенда — прямые вызовы сервисов через DI в рамках одного процесса (без HTTP API). Внешние сетевые обращения выполняются только к локальному серверу Ollama.

## Схема обработки встречи

1. Выбор файла записи и названия встречи в UI
2. Проверка зависимостей: FFmpeg, модель Whisper, доступность Ollama
3. Создание записи встречи в БД (статус `Created`)
4. Извлечение аудио через FFmpeg (mono WAV 16 кГц)
5. Транскрибация Whisper.net с сохранением сегментов и таймкодов
6. Чанкирование транскрипта (~до 6000 символов, с перекрытием)
7. Анализ каждого чанка LLM (темы, решения, поручения) с очисткой JSON
8. Дедупликация результатов по нормализованному тексту
9. Генерация итогового резюме и финальное сохранение протокола
10. Отображение протокола в UI, экспорт в Markdown или DOCX

## Требования

- Windows 10/11 (net8.0-windows), .NET 8 SDK
- [PostgreSQL](https://www.postgresql.org/) 16
- [FFmpeg](https://ffmpeg.org/) в PATH или указанный в конфигурации
- [Ollama](https://ollama.com/) с загруженной моделью (по умолчанию `llama3.1`)
- GGML-модель Whisper (например, `ggml-medium.bin`) в папке `models/`

## Конфигурация

Файл `src/MeetingProtocolApp/appsettings.json` (не попадает в git):

| Раздел | Параметр | Назначение |
|---|---|---|
| `ConnectionStrings` | `Default` | Строка подключения к PostgreSQL |
| `Paths` | `WhisperModel` | Путь к ggml-модели Whisper |
| `Paths` | `Storage` | Папка для аудио и экспортов |
| `Paths` | `FFmpeg` | Путь/команда FFmpeg |
| `Llm` | `BaseUrl` | Адрес сервера Ollama |
| `Llm` | `Model` | Имя LLM-модели |

## Сборка и запуск

```powershell
# 1. Создать базу и пользователя
psql -U postgres -c "CREATE USER meeting_app WITH PASSWORD '...';"
psql -U postgres -c "CREATE DATABASE meeting_protocol_db OWNER meeting_app;"

# 2. Применить миграции EF Core
dotnet ef database update -p src/MeetingProtocol.Infrastructure -s src/MeetingProtocolApp

# 3. Скачать модель Whisper в models/ (например, ggml-medium.bin)
# 4. Запустить Ollama и модель
ollama serve
ollama pull llama3.1

# 5. Сборка и запуск
dotnet build MeetingProtocolApp.sln
dotnet run --project src/MeetingProtocolApp
```

## Тесты

```powershell
dotnet test MeetingProtocolApp.sln
```

Покрыты: логика чанкинга (границы, перекрытие, таймкоды), дедупликация, экспорт DOCX (непустой файл, атомарная запись).

## Структура хранения

- `storage/audio/<meeting-id>/` — извлечённые аудиофайлы
- `models/` — ggml-модели Whisper (вне репозитория)
- Экспорты сохраняются рядом с выбранным пользователем путём; запись идёт через временный `*.tmp` файл с последующей атомарной заменой
