# Схема базы данных

```mermaid
erDiagram
    Projects ||--o{ Articles : "содержит (ON DELETE CASCADE)"
    Projects ||--o{ Attachments : "файлы (ON DELETE CASCADE)"
    AspNetUsers ||--o{ Attachments : "загрузил (RESTRICT)"
    AspNetUsers ||--o{ Articles : "автор (RESTRICT)"
    AspNetUsers ||--o{ Articles : "последний редактор (RESTRICT)"
    AspNetUsers }o--o{ AspNetRoles : "AspNetUserRoles"
    Projects {
      int Id PK
      varchar200 Name
      varchar200 NameNormalized UK
      varchar2000 Description
      timestamptz CreatedAt
      timestamptz UpdatedAt
    }
    Attachments {
      int Id PK
      int ProjectId FK
      varchar255 FileName
      varchar64 StoredName UK
      varchar150 ContentType
      bigint Size
      text UploaderId FK
      timestamptz UploadedAt
    }
    Articles {
      int Id PK
      int ProjectId FK
      varchar200 Title
      varchar200 TitleNormalized
      text Content
      text AuthorId FK
      text LastEditorId FK
      timestamptz CreatedAt
      timestamptz UpdatedAt
      int Version
    }
```

Таблицы `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` и др. создаёт ASP.NET Core Identity (пароли — только соль + необратимый PBKDF2-хеш, колонка `PasswordHash`; открытого пароля в БД нет). Роли: `Reader`, `Editor`, `Admin`.

Содержимое файлов хранится на диске (`Storage:Path`) под случайным именем `StoredName`, в БД — только метаданные..

## Индексы и ограничения
| Объект | Назначение |
|---|---|
| `Projects.NameNormalized` UNIQUE | уникальность названия проекта без учёта регистра |
| `Articles (ProjectId, TitleNormalized)` UNIQUE | уникальность заголовка внутри проекта без учёта регистра |
| `Articles (ProjectId, UpdatedAt)` | быстрые списки и сортировка по дате |
| FK `Articles.ProjectId → Projects.Id`, CASCADE | статья не существует без проекта; удаление проекта удаляет его статьи |
| FK `AuthorId`, `LastEditorId` → `AspNetUsers`, RESTRICT | целостность авторства |
| `Articles.Title`, `Articles.Content` GIN (`gin_trgm_ops`) | быстрый поиск `ILIKE '%…%'` (расширение `pg_trgm`) |
| Collation `natural_ru` (ICU, `kn-true`, без учёта регистра) | натуральная сортировка заголовков и названий проектов |
| `Articles.Version` | оптимистичная блокировка: `UPDATE ... WHERE Version = @v` |

`NameNormalized` и `TitleNormalized` = обрезанное по краям значение в верхнем регистре; заполняются приложением.
