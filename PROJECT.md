# תיאור פרויקט — FridayHelp

## 1. תקציר

מערכת FridayHelp מנהלת משבצות עזרה בימי שישי בקהילה, תפקידים שניתן להקצות להם עובדים, הסמכות של חברי הבית ויחסי שיבוץ בין ילדים למשבצות. הממשק מאפשר לצפות בלוח המשבצות, לנהל תפקידים והסמכות וליצור ולבטל שיבוצים.

המערכת מיועדת לחברי בית המחולקים לשני סוגי משתמשים בקוד ובמסד: `parent` עבור מנהל ומשתמש `child` לצפייה. השרת מחבר הרשאות JWT לבין תפקידי המשתמשים, ובצע את בדיקות הזכאות לשיבוץ לפני כתיבת רשומת `assignments`.

## 2. הבעיה והעקמום

ניהול השיבוץ מצריך התאמה בו־זמנית בין אדם, תפקיד ותאריך המשבצת. רשימה פשוטה של משבצים אינה מספיקה, משום שאדם עשוי להיות צעיר מדי לתפקיד, ללא הסמכה או עם הסמכה שפגה בתאריך מסוים, וכן עשוי להיות משובץ כבר למשבצת אחרת החופפת בזמן.

העקמום המרכזי הוא שהזכאות נשענת על שלושה תנאים הנבדקים בסדר קבוע בתאריך המשבצת: גיל מתאים לטווח הגילאים של התפקיד, קיום הסמכה תקפה אם התפקיד מחייב הסמכה, ואין חפיפה בין משבצות באותו תאריך.

זה אינו CRUD רגיל: `POST /api/assignments` לא מוסיף רק קשר בין משבצת לאדם. ההצלחה מחייבת פענוח של `birth_year`, טווח הגילאים בתפקיד, רשומת ההסמכה ותוקפה, זמני המשבצת והשיבוצים הקיימים. תנאים אלה נאכפים בשרת ב־`AssignmentService.CreateAsync` וב־`EligibilityService.CheckAll`.

ללא האכיפה השרתית ניתן היה לקבל תיעוד שגוי, למשל ילד שאינו בגיל הנדרש, הסמכה שפגה או שתי משבצות חופפות באותו יום. כל מצב כזה היה נשמר כנתון תקין ב־`assignments`, גם אם הממשק ניסה למנוע אותו. לכן בדיקת הזכאות מיושמת בתחילת כתיבת השיבוץ ואינה מסתמכת על סינון הלקוח.

## 3. משתמשים והרשאות

| תפקיד | מותר | אסור |
|---|---|---|
| `parent` | התחברות, שינוי סיסמה ופרטי המשתמש; צפייה בנתונים; יצירה, עדכון ומחיקה של אנשים, תפקידים, משבצות והסמכות; יצירה וביטול שיבוצים | — |
| `child` | התחברות, שינוי סיסמה ופרטי המשתמש; צפייה בנתונים ובשיבוצים האישיים; צפייה בלוח ובסעיפי זכאות | כתיבת אנשים, תפקידים, משבצות, הסמכות ושיבוצים |

האימות הוא JWT. האימתו מתבצע באמצעות `JwtBearerDefaults.AuthenticationScheme` ב־`Program.cs`, כולל בדיקת חתימה, מנפיק, קהל ו־`ValidateLifetime`. הטוקן תקף 60 דקות בהתאם ל־`AuthService.TokenMinutes` ב־`Services/AuthService.cs`. בקשת כתיבה של ילד מביאה ל־403 `FORBIDDEN` דרך `[Authorize(Roles = "parent")]` בקונטרולרים.

בקוד קיים גם endpoint התחברות אורח `POST /api/auth/guest`. הוא בוחר משתמש ילד פעיל ראשון ומייצר לו JWT לילד; הקוד לא מגדיר ערך `guest` עבור `member_type` במסד. לכן האורח מיושם כאפשרות התחברות, ולא כסוג הרשאה רביעי או מקביל לתפקידים.

## 4. ארכיטקטורה

```mermaid
flowchart LR
    C[לקוח React] --> A[FridayHelp Web API]
    A --> D[(SQL Server FridayHelp)]
    M[שרת MCP — לא מומש בקוד] -.-- D
```

פרויקטים שנמצאו בפועל תחת `Src/`:

| פרויקט | תיאור בפועל |
|---|---|
| `FridayHelp.Api` | שרת ASP.NET Core Web API net8.0 באמצעות EF Core ו־JWT |
| `FridayHelp.Tests` | בדיקות xUnit ל־net8.0 המחברות לפרויקט ה־API |
| `FridayHelp.McpServer` | תיקיית עבודה המכילה הנחיית MCP, ספריות NuGet זמינות וקבצי `_tmp_*`; לא נמצא קוד מקור של שרת MCP או קובץ פרויקט MCP פעיל |

טכנולוגיות כפי שהן מוגדרות בקבצים:

| שכבה | גרסה או חבילה בפועל |
|---|---|
| API | `net8.0`, C# 12 |
| Entity Framework | `Microsoft.EntityFrameworkCore.SqlServer` גרסה 8.0.11 |
| JWT | `Microsoft.AspNetCore.Authentication.JwtBearer` גרסה 8.0.11 |
| BCrypt | `BCrypt.Net-Next` גרסה 4.0.3 |
| ולידציה | `FluentValidation.AspNetCore` גרסה 11.3.0 |
| Swagger | `Swashbuckle.AspNetCore` גרסה 6.6.2 |
| לקוח | React 18.3.1, TypeScript 5.6.2, Vite 5.4.10 |
| ניתוב לקוח | `react-router-dom` 6.30.6 |
| קריאות HTTP | `axios` 1.7 |
| בדיקות | `xunit` 2.9.2, `xunit.runner.visualstudio` 2.8.2, `FluentAssertions` 6.12.0 |

## 5. מודל הנתונים

### 5.1 `household_members`

| עמודה | תיאור |
|---|---|
| `id` | מפתח ראשי, INT IDENTITY |
| `full_name` | שם מלא, NVARCHAR(100), חובה |
| `birth_year` | שנת לידה, בין 1930 ל־2027 במסד |
| `member_type` | `parent` או `child` |
| `is_active` | מצב פעילות, ברירת מחדל 1 |
| `password` | hash BCrypt, NVARCHAR(200), חובה |

מפתח ראשי: `id`.

מפתחות זרים: אין מפתח זר העולה מהטבלה זו.

הטבלה משמשת גם אנשים וגם משתמשים; כל אדם יכול להופיע כהורה־מנהל או כילד. `password` לעולם אינו מוחזר ממבנה MemberDto או JWT, אם כן התשובה ל־creation מחזירה temporary password באופן חד־פעמי לפי `MemberService.CreateAsync`.

### 5.2 `roles`

| עמודה | תיאור |
|---|---|
| `id` | מפתח ראשי, INT IDENTITY |
| `name` | שם ייחודי, NVARCHAR(80) |
| `min_age` | גיל מינימלי, אינו שלילי |
| `max_age` | גיל מקסימלי אופציונלי, לפחות כ־`min_age` |
| `min_people_required` | מספר אנשים נדרש, לפחות 1 |
| `requires_certification` | האם נדרשת הסמכה |
| `certification_valid_months` | אורך תוקף בחודשים, חיובי אם ההסמכה נדרשת |

מפתח ראשי: `id`; מפתח ייחודי: `name`.

מפתחות זרים: הטבלה מקושרת ל־`member_roles` ול־`friday_slots` מצד יחסי הכיוון ההפוך.

### 5.3 `member_roles`

| עמודה | תיאור |
|---|---|
| `member_id` | חלק מהמפתח המורכב; FK ל־`household_members.id` |
| `role_id` | חלק מהמפתח המורכב; FK ל־`roles.id` |
| `certified_on` | תאריך ההסמכה |
| `expires_on` | תאריך תפוגה, אחרי `certified_on` |

מפתח ראשי מורכב: `(member_id, role_id)`.

זוהי טבלת רבים-לרבים. ילד אחד יכול להיות מוסמך למספר תפקידים, ותפקיד אחד יכול להיות משויך למספר ילדים. אין גישה נכונה למימוש הקשר כמערך בעמודה יחידה; טבלת הקישור שומרת גם פרטי תוקף, ולכן היא אינה יחסי FK פשוטים בלבד.

### 5.4 `friday_slots`

| עמודה | תיאור |
|---|---|
| `id` | מפתח ראשי, INT IDENTITY |
| `slot_date` | תאריך המשבצת |
| `start_time` | שעת התחלה, TIME(0) |
| `end_time` | שעת סיום, TIME(0), מאוחר מההתחלה |
| `role_id` | FK ל־`roles.id` |

מפתח ראשי: `id`; מפתח זר: `role_id`.

### 5.5 `assignments`

| עמודה | תיאור |
|---|---|
| `id` | מפתח ראשי, INT IDENTITY |
| `slot_id` | FK ל־`friday_slots.id` |
| `member_id` | FK ל־`household_members.id` |
| `assigned_by` | FK ל־`household_members.id` |
| `created_at` | תאריך יצירה UTC, SYSUTCDATETIME כברירת מחדל |

מפתח ראשי: `id`; אינדקס ייחודי: `(slot_id, member_id)`.

המפתח `assigned_by` הוא קשר נפרד למשתמש שהשביץ, בנוסף לקשר `member_id` לאדם המשובץ.

```mermaid
erDiagram
    household_members ||--o{ member_roles : has
    roles ||--o{ member_roles : certifies
    roles ||--o{ friday_slots : contains
    friday_slots ||--o{ assignments : receives
    household_members ||--o{ assignments : assigned
    household_members ||--o{ assignments : assigned_by

    household_members {
        int id PK
        string full_name
        int birth_year
        string member_type
        bool is_active
        string password
    }
    roles {
        int id PK
        string name
        int min_age
        int max_age
        int min_people_required
        bool requires_certification
        int certification_valid_months
    }
    member_roles {
        int member_id PK_FK
        int role_id PK_FK
        date certified_on
        date expires_on
    }
    friday_slots {
        int id PK
        date slot_date
        time start_time
        time end_time
        int role_id FK
    }
    assignments {
        int id PK
        int slot_id FK
        int member_id FK
        int assigned_by FK
        datetime2 created_at
    }
```

## 6. הכלל העסקי

האכיפה נמצאת בשרת ולא בלקוח. בדיקת השיבוץ מתבצעת ב־`AssignmentService.CreateAsync` וב־`EligibilityService.CheckAll`.

סדר הבדיקות המדויק:

1. גיל: `slot_date.Year - member.birth_year`. ההפרש מחושב ללא בחינת חודש או יום. חייב להתקיים `age >= role.min_age`; אם `role.max_age` אינו NULL, חייב להתקיים גם `age <= role.max_age`. כשל מחזיר 409 `AGE_NOT_ELIGIBLE`, בפרטים `memberAge`, `minAge`, `maxAge`.
2. הסמכה: אם `role.requires_certification = 1`, מחפשים רשומה ב־`member_roles` עבור אותו `member_id` ואותו `role_id`. אין רשומה: 409 `CERTIFICATION_MISSING`, פרטים `memberId`, `roleId`. יש רשומה שפג תוקפה כאשר `expires_on < slot_date`: 409 `CERTIFICATION_EXPIRED`, פרטים `memberId`, `roleId`, `expiresOn`. תוקף בדיוק בתאריך המשבצת נחשב תקף. אם ההסמכה אינה נדרשת, השלב מדלג.
3. חפיפה: אדם אינו יכול להיות משובץ למשבצת אחרת באותו תאריך כאשר מתקיים `existing.start_time < new.end_time && existing.end_time > new.start_time`. כשל מחזיר 409 `TIME_OVERLAP`, בפרטים `conflictingSlotId`, `conflictingStartTime`, `conflictingEndTime`.

שיבוץ שכבר קיים באותה משבצת ובאותו אדם אינו עובר בדיקה נפרדת ומחזיר 409 `ALREADY_ASSIGNED` ב־`AssignmentService.CreateAsync`.

בכל 409 לא נוצרת רשומת `assignments`; שיבוץ כפול נבדק לפני השאר, והשגיאה נזרקת לפני ה־INSERT. הקוד פותח טרנזקציה ברמת `IsolationLevel.Serializable`, מבצע את הבדיקות ואת ה־INSERT בתוך אותה טרנזקציה, ורק לאחר שמירת השיבוץ מבצע commit.

## 7. API

כל הנתיבים מתחילים ב־`/api`. קונטרולרים מתחילים ב־`[Authorize]`, וכפתורי פעולות כתיבה מוגנים ב־`[Authorize(Roles = "parent")]` לפי קבצי הקונטרולרים.

| Method | Path | הרשאה | תיאור | קודי תגובה |
|---|---|---|---|---|
| POST | `/api/auth/login` | אנונימי | התחברות עם שם מלא וסיסמה | 200, 401 |
| POST | `/api/auth/guest` | אנונימי | התחברות כאורח לילד פעיל | 200, 401 |
| POST | `/api/auth/change-password` | מחובר | שינוי הסיסמה הנוכחית | 204, 400, 401 |
| GET | `/api/auth/me` | מחובר | פרטי המשתמש המחובר | 200, 401 |
| GET | `/api/members?search=&type=&page=&pageSize=` | מחובר | רשימת אנשים וחיפוש | 200 |
| GET | `/api/members/{id}` | מחובר | אדם בודד | 200, 404 |
| POST | `/api/members` | parent | יצירת אדם וסיסמה | 201, 400 |
| PUT | `/api/members/{id}` | parent | עדכון אדם | 200, 400, 404 |
| DELETE | `/api/members/{id}` | parent | מחיקת אדם | 204, 404, 409 |
| GET | `/api/roles?search=` | מחובר | רשימת תפקידים | 200 |
| POST | `/api/roles` | parent | יצירת תפקיד | 201, 400 |
| PUT | `/api/roles/{id}` | parent | עדכון תפקיד | 200, 400, 404 |
| DELETE | `/api/roles/{id}` | parent | מחיקת תפקיד | 204, 404, 409 |
| GET | `/api/roles/{id}/members` | מחובר | רשימת מוסמכים לתפקיד | 200, 404 |
| POST | `/api/member-roles` | parent | הוספת או חישוב הסמכה | 201, 400, 409 |
| DELETE | `/api/member-roles/{memberId}/{roleId}` | parent | ביטול הסמכה | 204, 404 |
| GET | `/api/slots?date=&roleId=&onlyMissing=` | מחובר | משבצות מסוננות | 200 |
| POST | `/api/slots` | parent | יצירת משבצת | 201, 400 |
| DELETE | `/api/slots/{id}` | parent | מחיקת משבצת | 204, 404, 409 |
| GET | `/api/slots/coverage?date=` | מחובר | כיסוי ותוצאות חובה | 200 |
| GET | `/api/assignments?slotId=&memberId=` | מחובר | רשימת שיבוצים מסוננת | 200 |
| GET | `/api/assignments/eligibility?slotId=` | מחובר | זכאות הילדים למשבצת | 200, 404 |
| POST | `/api/assignments` | parent | שיבוץ עם אכיפת הכלל העסקי | 201, 400, 403, 409 |
| DELETE | `/api/assignments/{id}` | parent | ביטול שיבוץ | 204, 404 |
| GET | `/api/me/assignments` | מחובר | שיבוצים של המשתמש לפי JWT | 200 |

דוגמאות מבנה התשובה:

הצלחה — `201 Created`:

```json
{
  "id": 53,
  "slotId": 12,
  "memberId": 7,
  "assignedBy": 1,
  "slotDate": "2027-01-08",
  "startTime": "09:00",
  "endTime": "10:30",
  "roleName": "תפקיד 5"
}
```

בקשה לא תקינה — `400 Bad Request`:

```json
{
  "code": "VALIDATION_ERROR",
  "message": "שגיאות ולידציה",
  "details": {
    "full_name": ["השם מלא חובה"]
  }
}
```

משתמש לא מורשה — `403 Forbidden`:

```json
{
  "code": "FORBIDDEN",
  "message": "פעולה זו מותרת למנהל בלבד",
  "details": null
}
```

כשל בכלל העסקי — `409 Conflict`:

```json
{
  "code": "CERTIFICATION_EXPIRED",
  "message": "ההסמכה של שם מלא 15 לתפקיד 'תפקיד 5' פגה ב-2027-01-01",
  "details": {
    "memberId": 15,
    "roleId": 5,
    "expiresOn": "2027-01-01"
  }
}
```

## 8. צד הלקוח

הלקוח נמצא ב־`client/` ומבוסס על React, TypeScript ו־Vite.

| מסך | מה מוצג |
|---|---|
| התחברות | שם משתמש וסיסמה; קריאת `/api/auth/login` או `/api/auth/guest`; שמירת הטוקן ב־`sessionStorage` |
| לוח היום | משבצות ליום נבחר, שעה, תפקיד, נדרש, משובץ, כיסוי ושמות המשובצים; ללא כפתורי כתיבה באורח |
| לוח סידור | חיפוש תפקיד או ילד, סינון תאריך ותפקיד, רק חסרות, מצב כיסוי, ביטול שיבוץ ומחיקת משבצת |
| טופס שיבוץ | בחירת משבצת, autocomplete לילדים זכאים ורשימת ילדים שנפסלו עם הסיבה |
| תפקידים והסמכות | טופס תפקיד, טווח גילאים, מספר נדרש, דגל הסמכה, תקופת תוקף, מוסמכים והוספה או ביטול הסמכה |
| האזור שלי | שיבוצים אישיים לפי הטוקן, תפקידים מוסמכים, תאריך הסמכה ותוקף וסטטוס בתוקף |

הנתיב `/api` של הלקוח מוגדר ב־`src/api/client.ts` דרך Axios עם `baseURL: '/api'`. `Vite` מפנה אותו ל־`http://localhost:5086` ב־`vite.config.ts`.

ל־Axios יש interceptor בקשות שמוסיף `Authorization: Bearer <token>` מה־`sessionStorage`. interceptor תגובות ממיר תגובת API ל־`ApiError`, ומנקה טוקן לאחר 401 כאשר המיקום אינו מסך ההתחברות.

מסכי הכתיבה מוגנים בצד הלקוח גם באמצעות `RequireParent` ב־`App.tsx`, אך הם אינם מהווים אכיפה; הקונטרולרים וה־JWT הם האכיפה האמיתית.

## 9. שרת ה-MCP

שרת MCP אינו נמצא בקוד במצב הנוכחי. בתיקיית `Src/FridayHelp.McpServer` קיימים רק קובצי הנחיות, ספריות NuGet זמינות ותיקיות `_tmp_*`; לא נמצא `Program.cs`, פרויקט `.csproj`, מחלקות Tools או קוד חיבור למסד.

החמישה הכלים שתוארו ב־`prompt-mcp.md` אינם ממומשים בקוד הנוכחי:

| כלי מתוכנן | קלט | פלט מתוכנן |
|---|---|---|
| `list_tables` | ללא | שמות חמש הטבלאות |
| `describe_table` | `table_name` | עמודות, סוגים, NULLability, מפתחות וקשרים, ללא `password` |
| `get_rows` | `table_name`, `page`, `page_size` | שורות מפונות ותוצאת סך שורות, עד 100 בכל עמוד |
| `get_slot_coverage` | `slot_date` בפורמט YYYY-MM-DD | כיסוי לכל משבצת באותו תאריך |
| `get_eligible_children` | `role_id`, `slot_date` | גיל, הרשמת הסמכה, תוקף וזכאות לכל ילד |

דרישות האבטחה המתוארות בהנחיית MCP אינן מומשות בקוד:

- משתמש קריאה בשם `mcp_reader`, הרשאת SELECT בלבד וחסימת שינוי או DDL.
- שאילתות עם פרמטרי `SqlParameter`, ולא חיבור מחרוזות או SQL חופשי.
- רשימת טבלאות סגורה ולסינון עמודת `password`.
- מחרוזת חיבור ממשתנה סביבה `MCP__ConnectionString`.
- תקשורת דרך stdio ללא כתיבה ל־`stdout` מלבד פרוטוקול MCP ולוגים ל־`stderr`.

אין בבסיס הקוד הנוכחי כלי כתיבה, ואין כלי המקבל SQL חופשי. אולם גם אין שרת מקודדת שמחוץ ל־API; לכן הסעיפים לעיל הם דרישות מתוכננות בלבד ולא מצב פועל.

## 10. אבטחה

### גיבוב סיסמאות

מומש באמצעות BCrypt.NET WorkFactor 12 ב־`MemberService.CreateAsync`, `MemberService.UpdateAsync` ו־`AuthService.ChangePasswordAsync`. שם משתמש וסיסמה נבדקים ב־`AuthService.LoginAsync`.

### JWT

מומש ב־`Program.cs` וב־`AuthService.CreateToken`. הטוקן HS256, תוקף 60 דקות, `sub`, `name`, `role` ו־`ClaimTypes.Role`. מפתחות Issuer, Audience ו־Key מגיעים מה־configuration.

### הגנת כוח גס

לא נמצאה הגבלת קצב, נעילת חשבון או middleware ייעודי לניסיון התחברות חוזר. קיימת בדיקה מפני timing עבור שם משתמש שלא נמצא דרך dummy BCrypt hash ב־`AuthService.LoginAsync`, אך זה אינו הגנה מפני ניסיון חוזר ומהיר.

### ולידציה בשרת

מומש באמצעות FluentValidation ב־`Validators/MemberValidators.cs`, ובדיקות שירותיות ב־`MemberService`, `RoleService`, `CertificationService`, `SlotService` ו־`AssignmentService`. תוצאות משתמשות במבנה שגיאה אחיד `{code,message,details}` דרך `ExceptionHandlingMiddleware`.

### CORS

מומש ב־`Program.cs`: origin ברירת מחדל `http://localhost:5173`, עם כל הכותרות והשיטות. מקור חלופי יכול להגיע מ־`Cors:AllowedOrigin` או מ־`Cors__AllowedOrigin` ב־configuration.

### סודות

מחרוזת החיבור וה־JWT נקראים ממשתני configuration ב־`Program.cs` וב־`AuthService.CreateToken`. התיעוד המצורף משתמש בשמות `ConnectionStrings__Default`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`. המפתח חסר ב־`appsettings.json` והוגדר בסביבה בסקריפט המקומי `run-dev.sh`.

הסקריפט המקומי מכיל מפתח dev ושם משתמשים בדמו; הם מיועדים להרצה מקומית ולא כסודות בפרודקשן.

## 11. הרצה

### דרישות מוקדם

- SDK .NET 8, מכוון ל־`net8.0`.
- Node.js ו־npm עבור Vite ו־React.
- SQL Server 2022 או SQL Server 2019/LocalDB לפי התיעוד בקובץ `README.md`.
- `sqlcmd` לטעינת SQL.

### הרצת מסד הנתונים

מ־שורש הפרויקט:

```bash
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i db/schema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i db/seed.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i db/readonly_user.sql
```

הסקריפטים יוצרים את מסד `FridayHelp`, את חמישה הטבלאות, נתוני דמו ומשתמש SQL לקריאה בשם `FridayHelpReader`, לא משתמש MCP בשם `mcp_reader`.

### משתני סביבה של ה־API

```bash
export ConnectionStrings__Default="Server=(localdb)\\MSSQLLocalDB;Database=FridayHelp;Trusted_Connection=True;TrustServerCertificate=True"
export Jwt__Key="dev-only-key-change-me-32-chars-minimum-0001"
export Jwt__Issuer="FridayHelp"
export Jwt__Audience="FridayHelpClient"
```

שם משתנה נוסף בתיעוד: `Cors__AllowedOrigin`, כאשר ברירת המחדל בקוד היא `http://localhost:5173`.

### הרצת API

```bash
cd Src/FridayHelp.Api
dotnet run
```

`launchSettings.json` מגדיר בסביבת Development כתובת `http://localhost:5086`. יש גם סקריפט Bash:

```bash
cd Src/FridayHelp.Api
bash run-dev.sh
```

הסקריפט מגדיר פורט `5080`, לכן הוא שונה מ־`applicationUrl` ב־`launchSettings.json`; יש לתת עדיפות למצב הריצה בפועל שנבחר.

### הרצת לקוח

```bash
cd client
npm install
npm run dev
```

Vite מוגדר לפורט 5173 ולהעברת `/api` ל־`http://localhost:5086`.

### הרצת MCP

לא נמצאה פקודה פעילות להרצה, משום שאין פרויקט MCP קיים בקוד. `prompt-mcp.md` מתארת תהליך Inspector מתוכנן, אך אין פקודת `dotnet run --project` שניתנת לאימות כעת.

### הרצת בדיקות

```bash
cd Src/FridayHelp.Tests
dotnet test
```

פרויקט הבדיקות מכיל שבע בדיקות ל־`AssignmentService.CreateAsync`, לפי `AssignmentServiceTests.cs`.

## 12. מבנה הפרויקט

```text
AI/
├── db/
│   ├── schema.sql
│   ├── seed.sql
│   ├── readonly_user.sql
├── client/
│   ├── src/
│   │   ├── api/
│   │   ├── components/
│   │   ├── hooks/
│   │   ├── pages/
│   │   ├── types/
│   │   └── utils/
│   ├── public/
│   ├── package.json
│   └── vite.config.ts
├── Src/
│   ├── FridayHelp.Api/
│   │   ├── Controllers/
│   │   ├── Dtos/
│   │   ├── Middleware/
│   │   ├── Models/
│   │   ├── Repositories/
│   │   ├── Services/
│   │   ├── Validators/
│   │   └── Program.cs
│   ├── FridayHelp.McpServer/
│   │   ├── prompt-mcp.md
│   │   ├── חבילות NuGet זמינות
│   │   └── תיקיות ארכיון זמניות
│   └── FridayHelp.Tests/
├── README.md
├── prompt-v1 (1).md
├── prompt-mcp.md
└── prompt-project-md.md
```

- `db/` מכיל יצירת מסד, נתוני דמו ומשתמש קריאה SQL.
- `Controllers/` ממפה נתיבים ותפקידי הרשאה.
- `Dtos/` מגדיר מבני בקשה ותשובה.
- `Models/` מייצג את ישויות EF Core.
- `Repositories/AppDbContext.cs` מגדיר מפות טבלה ויחסים.
- `Services/` מכיל לוגיקה עסקית, אימות והרשאות.
- `Middleware/` ממיר חריגים לתשובות API אחידות.
- `Validators/` מגדיר ולידציית FluentValidation.
- `client/src/pages/` מכיל את המסכים.
- `client/src/api/` מכיל Axios, interceptor וקבוצות קריאות API.
- `FridayHelp.Tests/` מכיל בדיקות מצב של `AssignmentService`.

## 13. מצב המימוש

| דרישה מהמטלה | מצב | היכן |
|---|---|---|
| מערכת Full Stack לשיבוץ עזרה | מומש | `FridayHelp.Api`, `client`, `db` |
| שני תפקידי משתמש | מומש | CHECK ב־`db/schema.sql`; Claims ו־Authorize ב־`Program.cs` ו־`AuthService.cs` |
| התחברות JWT | מומש | `AuthController.Login`, `AuthService.LoginAsync`, `Program.cs` |
| תוקף טוקן 60 דקות | מומש | `AuthService.TokenMinutes` |
| BCrypt WorkFactor 12 | מומש | `AuthService.cs`, `MemberService.cs` |
| כלל גיל בתאריך משבצת | מומש | `EligibilityService.CheckAge` |
| כלל הסמכה לפני וכולל תוקף | מומש | `EligibilityService.CheckCertification` |
| כלל חפיפה בזמן | מומש | `EligibilityService.CheckOverlap` |
| סדר התנאים והפסקה בראשון | מומש | `EligibilityService.CheckAll` |
| טרנזקציה SERIALIZABLE | מומש בקוד | `AssignmentService.CreateAsync` |
| אין כתיבה ב־409 | מומש ונבדק | `AssignmentService.CreateAsync`; `AssignmentServiceTests.cs` |
| הרשאות parent בלבד לכתיבה | מומש | Attributes בקונטרולרים |
| השיבוצים שלי לפי JWT | מומש | `MeController.MyAssignments` |
| assigned_by מהטוקן | מומש | `AssignmentsController.Create` ו־`GetMemberId` |
| מודל נתונים עם חמישה טבלאות | מומש | `db/schema.sql`, `AppDbContext.cs` |
| קשר רבים-לרבים `member_roles` | מומש | `db/schema.sql`, `AppDbContext.cs` |
| מחיקות מוגנות | מומש חלקית/ככל שנבדק בקוד | `MemberService.DeleteAsync`, `RoleService.DeleteAsync`, `SlotService.DeleteAsync` |
| FluentValidation ולידציית שירות | מומש | `MemberValidators.cs`, שירותים ומצב־תגובה אחיד |
| CORS | מומש | `Program.cs` |
| סודות ממשתני סביבה | מומש | `Program.cs`, `AuthService.cs`, `run-dev.sh` |
| הגנת כוח גס | לא מומש | אין קוד rate limiting/lockout; רק DummyHash |
| MCP חמישה כלי | לא מומש | לא נמצא קוד שרת MCP בפועל |
| משתמש SQL `mcp_reader` | לא מומש | קיים `FridayHelpReader` ב־`readonly_user.sql` בלבד |
| MCP stdio/log stderr | לא מומש | לא נמצא קובץ MCP executable |
| MCP ללא SQL חופשי/כתיבה | אינו ניתן לאימות — ארכיטקטורה מתוכננת בלבד | `prompt-mcp.md` |
| בדיקות משפט עסקי | מומש | שבע בדיקות ב־`AssignmentServiceTests.cs` |
| Swagger | מומש בסביבת Development | `Program.cs` |
| הרחבת זמן בחודש | לא אושרה במימוש | ה־seed מכיל נתוני תוקף; אין פונקציה שנראית משותפת ל־certification_valid_months |

## 14. מגבלות וידועים

- שרת MCP חסר ונמצא רק בתוצרי עבודה ותיעוד; לא ניתן להריץ אותו או לבדוק את כלי MCP.
- משתמש הקריאה שב־`db/readonly_user.sql` נקרא `FridayHelpReader`, ולא `mcp_reader` המתואר בהנחיית MCP.
- אין ממשק HTTP או ארכיטקטורה לאימות משתמשים בשרת MCP, משום שאין שרת כזה.
- אין הגבלת קצב לכניסות; dummy BCrypt משווה זמן כאשר שם המשתמש אינו קיים, אך אינו מגביל ניסיונות.
- אין `prompt-final.md` בתיקיית השורש; ה־metadata לשילוב ה־MCP נשען על `prompt-v1 (1).md`, `prompt-mcp.md` ועל תיקיית MCP.
- ה־seed כולל נתוני דמו עם תאריכים דינמיים וחישובי זמן; נתוני הדמו יכולים להשתנות בהתאם לתאריך הרצה.
- הסקריפט `run-dev.sh` מגדיר port 5080 בעוד `launchSettings.json` מגדיר 5086; יש לבחור פרופיל הרצה ולהתאים הגדרות לפי הצורך.
- ההרצה המלאה תלויה ב־SQL Server זמין ובשמות משתני סביבה; התיעוד אינו מגדיר קובץ `.env` פעיל.
- המסך מציג חישובי התאמה דרך endpoint ייעודי, אך האכיפה האמיתית נשארת ב־AssignmentService ולא משנה מבנה ה־409 לפני כתיבה.
