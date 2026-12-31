# Graphify — граф знаний кодовой базы Monolith

В этой папке хранится отчёт по графу знаний ([GRAPH_REPORT.md](GRAPH_REPORT.md)) и собирается локальный `graph.json` для структурного анализа кода (`graphify` CLI и MCP-сервер).

## Что хранится в Git, а что генерируется локально

- **В Git:** `graphify-out/README.md`, `graphify-out/GRAPH_REPORT.md` и скрипт сборки `Tools/build_graphify.py`.
- **Игнорируется `.gitignore`:** `graphify-out/graph.json` (~265 МБ — превышает лимит GitHub в 100 МБ), `graphify-out/sub/` (подграфы и AST-кэш), `.graphify_*` и HTML-выгрузка.

## Какие проекты индексируются

Скрипт `Tools/build_graphify.py` запускает локальное AST-извлечение (`--code-only`, без затрат на LLM) по пяти C#-проектам и объединяет их через `graphify merge-graphs`:

- `Content.Shared`
- `Content.Server`
- `Content.Client` (включая `.xaml`)
- `Content.Shared.Database`
- `Content.Server.Database` (с исключением `Migrations/`)

`Resources/Prototypes` не включён намеренно: прототипы SS14 — это корневые YAML-массивы (`- type: ...`), которые AST-экстрактор `graphify` пропускает как `data yaml` (0 узлов и 0 рёбер).

## Установка на новом устройстве

Требуется **Python 3.11.5 – 3.14**.

```bash
python -m pip install --user graphifyy
```

> **Примечание для старых CPU без AVX/SSE4.2** (например, AMD Phenom II): `numpy 2.4+` может падать с `WinError 1114` при загрузке `_multiarray_umath`. В этом случае закрепите `numpy==2.3.5`:
>
> ```bash
> python -m pip install --user "numpy==2.3.5"
> ```

## Сборка и обновление графа

Запускайте из корня репозитория:

```bash
python Tools/build_graphify.py
```

При первом запуске полная сборка занимает несколько минут (в зависимости от CPU); повторные запуски используют AST-кэш в `graphify-out/sub/*/graphify-out/` и проходят значительно быстрее.

### Полезные флаги скрипта

| Флаг | Назначение |
| :--- | :--- |
| `--dry-run` | Показать все команды без фактического запуска |
| `--skip-sub-reports` | Не генерировать отдельные `GRAPH_REPORT.md` внутри `graphify-out/sub/*` |
| `--html` | Сгенерировать также `graph.html` (по умолчанию отключено из-за >5 000 узлов; при включении агрегируется по сообществам) |
| `--enable-llm` | Разрешить настроенный LLM-бэкенд для именования сообществ (по умолчанию `GRAPHIFY_BACKEND=none` — детерминированные имена по главным узлам) |
| `--python <path>` | Явно указать интерпретатор Python с установленным `graphifyy` |

## Как пользоваться графом

После сборки `graphify-out/graph.json` доступны CLI-команды (из корня репозитория) и MCP-инструменты `graphify`:

```bash
# Где определён символ
python -m graphify def AtmosphereSystem

# Кто вызывает / кого вызывает символ
python -m graphify callers TryHandle
python -m graphify callees TryHandle

# Цепочка вызовов или кратчайший путь между узлами
python -m graphify chain FromSymbol ToSymbol
python -m graphify path "AtmosphereSystem" "DamageSpecifier"

# Ключевые архитектурные узлы (god nodes) и объяснение узла
python -m graphify god-nodes --top 15
python -m graphify explain "ServerGameTicker"

# Поисковый запрос по графу (BFS / DFS)
python -m graphify query "how does station radio work"
```

> **Примечание:** поскольку каждый проект индексируется отдельно и затем объединяется через `merge-graphs`, пути в `def`/`callers` отображаются относительно корня своего подпроекта (например, `Atmos/EntitySystems/AtmosphereSystem.API.cs:17`), а имя сборки хранится в поле `repo` узла (`Content.Shared`, `Content.Server`, `Content.Client` и т.д.).
