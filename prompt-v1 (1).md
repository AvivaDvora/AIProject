# prompt-v1.md

## 1. Role

אתה מהנדס Full Stack בכיר עם 10 שנות ניסיון ב-.NET Web API, ב-EF Core וב-SQL Server, ועם ניסיון בכתיבת שרתי MCP ב-C#. אתה כותב קוד production-grade: שכבות מופרדות, ולידציה בשרת, טיפול שגיאות אחיד, ובדיקות. אתה עובד בשלבים ומדווח אחרי כל שלב לפני שממשיך הלאה.

## 2. Instructions

בנה מערכת Full Stack מלאה לניהול שיבוץ עזרה ביום שישי בקהילה, לפי המפרט שלהלן, בשלמותו. אל תמציא דרישות שאינן מפורטות, ואל תדלג על דרישה שמפורטת. אם דרישה חסרה או סותרת — עצור ושאל שאלה ממוקדת אחת לפני שאתה כותב קוד.

**לפני שאתה כותב שורת קוד:** הצג תוכנית עבודה מפורטת הכוללת את רשימת הקבצים, סדר הבנייה, ומה תהיה הבדיקה של כל שלב. המתן לאישור.

## 3. Context

**המערכת:** ניהול סידור העבודה של עזרה לקראת שבת בקהילה — תפקידים, הסמכות, משבצות זמן ושיבוצים. המערכת אוכפת שהאדם המשובץ מתאים לתפקיד *בזמן המשימה* ולא משובץ פעמיים באותה שעה.

**המשתמשים (שני תפקידים בלבד):**
- **הורה־מנהל (parent)** — הרשאת ניהול מלאה: מגדיר תפקידים ומשבצות, משבץ ילדים, מנהל הסמכות, רואה חוסרים.
- **ילד (child)** — צפייה בלבד: רואה את השיבוצים שלו, את תפקידיו, ואת תאריך תפוגת הסמכתו. אינו יכול לשבץ, לערוך או למחוק.

**העקמום של הפרויקט (זה לב המערכת — אסור לוותר עליו):** ילד יכול למלא תפקיד רק אם מתקיימים שלושה תנאים *בתאריך המשבצת*: גילו מתאים לטווח הגילים של התפקיד, הוא הוסמך לתפקיד, וההסמכה טרם פגה. תנאים אלה נאכפים בשרת, לא בלקוח.

## 4. Technologies

השתמש בגרסאות הבאות בלבד. אל תמציא שמות חבילות או ממשקים שאינם קיימים.

| שכבה | טכנולוגיה וגרסה |
|---|---|
| צד לקוח | React 18 עם TypeScript 5.4, Vite 5 |
| ניתוב | react-router-dom 6 |
| קריאות HTTP | axios 1.7 |
| צד שרת | .NET 8 Web API (C# 12) |
| ORM | Microsoft.EntityFrameworkCore.SqlServer 8.0 |
| ולידציה | FluentValidation.AspNetCore 11 |
| תיעוד API | Swashbuckle.AspNetCore 6 |
| מסד נתונים | SQL Server 2022 |
| שרת MCP | .NET 8 Console, חבילות `ModelContextProtocol` ו-`Microsoft.Extensions.Hosting` |
| בדיקות | xUnit + FluentAssertions |

## 5. Data Model

צור בדיוק את הטבלאות האלה. שמות טבלאות ועמודות ב-snake_case, שמות מחלקות ב-PascalCase.

### `household_members`
| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| id | INT IDENTITY | PK |
| full_name | NVARCHAR(100) | NOT NULL |
| birth_year | INT | NOT NULL, CHECK BETWEEN 1930 AND 2027 |
| member_type | NVARCHAR(10) | NOT NULL, CHECK IN ('parent','child') |
| is_active | BIT | NOT NULL DEFAULT 1 |
| password | NVARCHAR(200) | NOT NULL — גיבוב BCrypt של סיסמת ההתחברות (ראה סעיף 10) |

### `roles`
| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| id | INT IDENTITY | PK |
| name | NVARCHAR(80) | NOT NULL, UNIQUE |
| min_age | INT | NOT NULL, CHECK >= 0 |
| max_age | INT | NULL, CHECK (max_age IS NULL OR max_age >= min_age) |
| min_people_required | INT | NOT NULL, CHECK >= 1 |
| requires_certification | BIT | NOT NULL DEFAULT 0 |
| certification_valid_months | INT | NULL, CHECK (certification_valid_months IS NULL OR certification_valid_months > 0) |

### `member_roles` — הקשר רבים-לרבים
| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| member_id | INT | FK → household_members(id), PK מורכב |
| role_id | INT | FK → roles(id), PK מורכב |
| certified_on | DATE | NOT NULL |
| expires_on | DATE | NOT NULL, CHECK (expires_on > certified_on) |

קשר רבים-לרבים טבעי: ילד ממלא כמה תפקידים, ותפקיד מאויש בכמה ילדים. `expires_on` מחושב בשרת כ-`certified_on` ועוד `roles.certification_valid_months` חודשים, ואינו מתקבל מהלקוח.

### `friday_slots`
| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| id | INT IDENTITY | PK |
| slot_date | DATE | NOT NULL |
| start_time | TIME | NOT NULL |
| end_time | TIME | NOT NULL, CHECK (end_time > start_time) |
| role_id | INT | NOT NULL, FK → roles(id) |

### `assignments`
| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| id | INT IDENTITY | PK |
| slot_id | INT | NOT NULL, FK → friday_slots(id) |
| member_id | INT | NOT NULL, FK → household_members(id) |
| assigned_by | INT | NOT NULL, FK → household_members(id) |
| created_at | DATETIME2 | NOT NULL DEFAULT SYSUTCDATETIME() |
| | | UNIQUE(slot_id, member_id) |

**קשרים:** `household_members` ↔ `roles` (רבים-לרבים דרך `member_roles`) · `roles` → `friday_slots` (1:N) · `friday_slots` → `assignments` (1:N) · `household_members` → `assignments` (1:N, פעמיים: member_id ו-assigned_by).

## 6. API

כל נתיב תחת `/api`. כל תשובה ב-JSON. כל שגיאה מוחזרת במבנה אחיד:

```json
{
  "code": "CERTIFICATION_EXPIRED",
  "message": "ההסמכה של דוד כהן לתפקיד 'חימום תבשילים' פגה ב-2026-11-01",
  "details": { "memberId": 7, "roleId": 3, "expiresOn": "2026-11-01" }
}
```

| Method | Path | תיאור | קודים |
|---|---|---|---|
| POST | `/api/auth/login` | התחברות | 200 / 401 |
| POST | `/api/auth/change-password` | שינוי סיסמה | 204 / 400 / 401 |
| GET | `/api/auth/me` | פרטי המשתמש המחובר | 200 / 401 |
| GET | `/api/members?search=&type=&page=&pageSize=` | רשימת אנשים עם חיפוש וסינון | 200 |
| GET | `/api/members/{id}` | אדם בודד | 200 / 404 |
| POST | `/api/members` | יצירת אדם | 201 / 400 |
| PUT | `/api/members/{id}` | עדכון | 200 / 400 / 404 |
| DELETE | `/api/members/{id}` | מחיקה | 204 / 404 / 409 |
| GET | `/api/roles?search=` | רשימת תפקידים | 200 |
| POST | `/api/roles` | יצירת תפקיד | 201 / 400 |
| PUT | `/api/roles/{id}` | עדכון | 200 / 400 / 404 |
| DELETE | `/api/roles/{id}` | מחיקה | 204 / 404 / 409 |
| GET | `/api/roles/{id}/members` | מוסמכים לתפקיד | 200 / 404 |
| POST | `/api/member-roles` | הסמכת אדם לתפקיד | 201 / 400 / 409 |
| DELETE | `/api/member-roles/{memberId}/{roleId}` | ביטול הסמכה | 204 / 404 |
| GET | `/api/slots?date=&roleId=&onlyMissing=` | משבצות עם סינון | 200 |
| POST | `/api/slots` | יצירת משבצת | 201 / 400 |
| DELETE | `/api/slots/{id}` | מחיקת משבצת | 204 / 404 / 409 |
| GET | `/api/assignments?slotId=&memberId=` | שיבוצים | 200 |
| POST | `/api/assignments` | **שיבוץ — הכלל העסקי כאן** | 201 / 400 / 403 / 409 |
| DELETE | `/api/assignments/{id}` | ביטול שיבוץ | 204 / 404 |
| GET | `/api/slots/coverage?date=` | כיסוי מול נדרש | 200 |
| GET | `/api/me/assignments` | השיבוצים של המשתמש המחובר | 200 |

**מבנה בקשה ל-`POST /api/assignments`:**
```json
{ "slotId": 12, "memberId": 7 }
```
`assigned_by` נקבע מהמשתמש המחובר, ולא מתקבל מהלקוח.

**מבנה תשובה ל-`GET /api/slots/coverage?date=2027-01-08`:**
```json
[
  { "slotId": 12, "roleName": "חימום תבשילים", "startTime": "09:00", "endTime": "10:30",
    "required": 2, "assigned": 1, "missing": 1, "coveragePercent": 50 }
]
```

## 7. Business Rules

### הכלל המרכזי — `POST /api/assignments`

בדוק את שלושת התנאים האלה **בסדר הזה**, ועצור בראשון שנכשל:

**תנאי 1 — התאמת גיל.** חשב את גיל הילד בתאריך `friday_slots.slot_date` לפי `birth_year` (הפרש שנים, ללא התחשבות בחודש). הגיל חייב להיות `>= roles.min_age`, ואם `roles.max_age` אינו NULL — גם `<= roles.max_age`. אחרת החזר **409** עם `code: "AGE_NOT_ELIGIBLE"`, ובפרטי השגיאה: `memberAge`, `minAge`, `maxAge`.

**תנאי 2 — תוקף הסמכה.** אם `roles.requires_certification = 1`: חייב להתקיים ב-`member_roles` רשומה לאותו (member_id, role_id) שבה `expires_on >= slot_date`. אם אין רשומה כלל → **409** עם `code: "CERTIFICATION_MISSING"`. אם יש רשומה אך `expires_on < slot_date` → **409** עם `code: "CERTIFICATION_EXPIRED"` ובפרטי השגיאה `expiresOn`. אם `requires_certification = 0` — דלג על התנאי.

**תנאי 3 — חפיפה בזמן.** אסור שלאדם יהיה שיבוץ קיים במשבצת אחרת באותו `slot_date` שבה מתקיים `existing.start_time < new.end_time AND existing.end_time > new.start_time`. אחרת החזר **409** עם `code: "TIME_OVERLAP"` ובפרטי השגיאה `conflictingSlotId`, `conflictingStartTime`, `conflictingEndTime`.

**בכל מקרה של 409 — השיבוץ אינו נכתב.** לא נוצרת רשומה ב-`assignments`, לא מתבצע שום עדכון צדדי, ולא נשלחת הודעה. בצע את הבדיקות ואת ה-INSERT בטרנזקציה אחת עם רמת בידוד `SERIALIZABLE`, כדי למנוע מרוץ בין בקשות מקבילות.

### כללי הרשאה

- כל פעולות הכתיבה (`POST`/`PUT`/`DELETE`) מותרות רק ל-`member_type = 'parent'`. ילד שמנסה → **403** עם `code: "FORBIDDEN"`.
- `GET /api/me/assignments` מחזיר רק את השיבוצים של המשתמש המחובר.

### כללי מחיקה

- מחיקת אדם שיש לו שיבוצים → **409** עם `code: "MEMBER_HAS_ASSIGNMENTS"`.
- מחיקת תפקיד שיש לו משבצות או הסמכות → **409** עם `code: "ROLE_IN_USE"`.
- מחיקת משבצת שיש לה שיבוצים → **409** עם `code: "SLOT_HAS_ASSIGNMENTS"`.

### ולידציה — קודי 400

החזר **400** עם `code: "VALIDATION_ERROR"` ורשימת שגיאות לכל שדה בנפרד:

| שדה | כלל |
|---|---|
| `full_name` | חובה, 1–100 תווים |
| `birth_year` | חובה, בין 1930 ל-2027 |
| `member_type` | חובה, אחד מ-`parent`, `child` |
| `password` | חובה ביצירת אדם, 8–72 תווים, לפחות אות וספרה, לא מכיל את שם המשתמש |
| `roles.name` | חובה, 1–80 תווים, ייחודי (אחרת 409 `ROLE_NAME_EXISTS`) |
| `roles.min_age` | חובה, ≥ 0 |
| `roles.max_age` | אם קיים — ≥ `min_age` |
| `roles.min_people_required` | חובה, ≥ 1 |
| `certification_valid_months` | חובה אם `requires_certification = 1`, > 0 |
| `slot_date` | חובה, תאריך עתידי או היום |
| `start_time` / `end_time` | חובה, `end_time > start_time` |
| `member-roles.certified_on` | חובה, לא בעתיד |

## 8. Screens

### מסך 0 — התחברות
- שדות: שם משתמש, סיסמה. כפתור "התחבר".
- הצגת שגיאה לפי `code`: `INVALID_CREDENTIALS` → "שם משתמש או סיסמה שגויים".
- הטוקן נשמר ב-`sessionStorage` (לא `localStorage`), ונשלח ב-header `Authorization: Bearer`. בהתנתקות — מחיקת הטוקן.

### מסך 1 — לוח סידור (הורה־מנהל)
- **מוצג:** טבלת משבצות ליום שישי נבחר — שעה, תפקיד, נדרש, משובץ, חסר, מצב כיסוי (ירוק/אדום), שמות המשובצים.
- **חיפוש:** לפי שם תפקיד או שם ילד.
- **סינון:** לפי תאריך, תפקיד, "רק משבצות חסרות".
- **פעולות:** פתיחת פאנל שיבוץ למשבצת, ביטול שיבוץ, מעבר לטופס יצירת משבצת.
- **הצגת 409:** הודעה ברורה עם סיבת הדחייה המדויקת ("ההסמכה פגה ב-...", "גיל 9 — התפקיד דורש 12+", "חפיפה עם משבצת 09:00–10:30") — לא הודעה גנרית.

### מסך 2 — טופס שיבוץ (הורה־מנהל)
- **שדות:** משבצת (נבחרת מראש), ילד (autocomplete), הערה אופציונלית.
- **התנהגות:** רשימת הילדים מסוננת למי שעומד בכל שלושת התנאים בתאריך המשבצת. ילדים שהוסרו מוצגים באזור נפרד עם הסבר לכל אחד ("גיל לא מתאים", "ההסמכה פגה ב-...", "חפיפה בשעה ...").
- **בדיקות תקינות בצד לקוח:** שדות חובה, תאריך עתידי. **השרת הוא האכיפה האמתית** — גם אם הלקוח נעקף, ה-409 מוחזר.

### מסך 3 — ניהול תפקידים והסמכות (הורה־מנהל)
- רשימת תפקידים עם טווח גילים, `min_people_required`, האם נדרשת הסמכה ומשך תוקפה.
- לכל תפקיד: רשימת מוסמכים עם `certified_on`, `expires_on`, וסימון "פג תוקף" או "פג בקרוב" (בתוך 30 יום).
- פעולות: יצירה, עדכון, מחיקה, הוספת הסמכה, ביטול הסמכה.

### מסך 4 — האזור שלי (ילד)
- השיבוצים שלי לשבועות הקרובים: תאריך, שעה, תפקיד.
- התפקידים שלי ותאריך תפוגת ההסמכה, עם הדגשה של הסמכה שפגה או תפוג בקרוב.
- ללא כפתורי עריכה, שיבוץ או מחיקה.

## 10. Authentication & Authorization

### 10.1 התחברות

`POST /api/auth/login` — גוף: `{ "username": "<full_name>", "password": "..." }`

תהליך השרת:
1. שלוף את `household_members` לפי `full_name` (או לפי שם משתמש ייעודי). אם אין — בצע השוואת BCrypt מול hash דמה (זמן תגובה אחיד) והחזר **401** `INVALID_CREDENTIALS`.
2. אמת את הסיסמה מול `password` באמצעות `BCrypt.Verify`. אם נכשל — **401** `INVALID_CREDENTIALS`.
3. אם הצליח — החזר **200**:
```json
{
  "token": "<JWT>",
  "expiresAt": "2027-01-08T12:00:00Z",
  "user": { "memberId": 7, "fullName": "דוד כהן", "memberType": "parent" }
}
```

**התשובה אינה מכילה את שדה `password` — בשום מקרה ובשום endpoint.**

### 10.2 מבנה ה-JWT

- חתום ב-HS256 עם מפתח מ-`Jwt__Key` (משתנה סביבה, לפחות 32 תווים). **אסור לכתוב מפתח בקוד או ב-Git.**
- תוקף: **60 דקות**. `Jwt__Issuer` ו-`Jwt__Audience` ממשתני סביבה.
- Claims: `sub` = member_id, `name` = full_name, `role` = `member_type` (`parent` או `child`).
- אין claims רגישים.

### 10.3 הרשאות

| פעולה | parent | child |
|---|---|---|
| `GET /api/slots`, `/api/roles`, `/api/members` | ✅ | ✅ |
| `GET /api/me/assignments` | ✅ | ✅ |
| `POST`/`PUT`/`DELETE` על members, roles, member-roles, slots, assignments | ✅ | ❌ **403** |

- כל endpoint למעט `/api/auth/login` דורש `[Authorize]`. בקשה ללא טוקן או עם טוקן פג → **401**.
- פעולות כתיבה מוגנות ב-`[Authorize(Roles = "parent")]`. ילד שמנסה → **403** `FORBIDDEN`.
- `GET /api/me/assignments` מסנן לפי `sub` מהטוקן — **לא לפי פרמטר שהלקוח שולח**.
- `assigned_by` נקבע מ-`sub` שבטוקן, ולא מתקבל מהלקוח.

### 10.4 ניהול סיסמאות

- **גיבוב:** BCrypt.Net-Next 4.0 עם WorkFactor 12. **אסור** לשמור סיסמה בטקסט גלוי, ב-log, או להחזיר אותה בתשובה.
- **מדיניות סיסמה (נאכפת בשרת):** אורך 8–72 תווים; לפחות אות אחת וספרה אחת; אסור שהסיסמה תכיל את שם המשתמש.
- `POST /api/auth/change-password` — דורש טוקן. גוף: `{ "currentPassword", "newPassword" }`. `currentPassword` שגוי → **400** `WRONG_CURRENT_PASSWORD`. אחרת עדכן hash והחזר **204**.
- **הקצאת סיסמה ראשונית:** הורה־מנהל יוצר אדם עם סיסמה זמנית. הסיסמה מוצגת **פעם אחת** בתשובת היצירה ואינה נשמרת בשום מקום בטקסט גלוי.
- **אין endpoint שמחזיר סיסמה קיימת — אין כזה דבר.** סיסמה מגובבת אינה ניתנת לשחזור.

## 9. Structure & Style

### Backend
```
/Src
  /FridayHelp.Api
    /Controllers      — MembersController, RolesController, SlotsController, AssignmentsController, MeController
    /Services         — AssignmentService (הכלל העסקי), CertificationService, EligibilityService
    /Repositories     — גישה ל-DB דרך EF Core
    /Models           — ישויות EF
    /Dtos             — Request/Response נפרדים מהישויות
    /Validators       — FluentValidation
    /Middleware       — ExceptionHandlingMiddleware (מיפוי אחיד לסטטוסים)
    Program.cs
  /FridayHelp.Tests   — xUnit
```
- שמות מחלקות ומתודות ב-PascalCase, משתנים ב-camelCase, שדות פרטיים עם `_` לפני.
- אין לוגיקה עסקית בקונטרולר — הקונטרולר מפרסר, קורא ל-Service, וממפה לתשובה.
- כל Service מקבל ממשק ומוזרק ב-DI.
- אין קוד כפול: בדיקת הזכאות יושבת במקום אחד ומשמשת גם את ה-API וגם את שרת ה-MCP.

### Frontend
```
/src
  /api        — לקוח HTTP טיפוסי (axios + טיפוסים)
  /components — Table, Form, Autocomplete, ErrorBanner
  /pages      — ScheduleBoard, AssignmentForm, RolesAdmin, MyArea
  /hooks      — useMembers, useSlots, useAssignments
  /types      — טיפוסים משותפים
```
- TypeScript עם `strict: true`. אין `any`.
- כל קריאת API עוברת דרך שכבת `api` — אין `fetch` ישיר ברכיב.
- הודעות שגיאה מוצגות לפי `code` מהשרת, עם מלל בעברית לכל קוד.

## 10. Security

- **ולידציה בשרת בכל endpoint** — לא להסתמך על הלקוח בשום מקרה.
- **סיסמאות:** מגובבות ב-BCrypt (WorkFactor 12) בלבד. אסור לשמור סיסמה בטקסט גלוי, ב-log, או להחזיר אותה בתשובה — למעט הסיסמה הזמנית בעת יצירת חשבון, פעם אחת בלבד.
- **אין סודות, מפתחות או מחרוזות חיבור בקוד או ב-Git.** מחרוזת החיבור של ה-API נקראת ממשתנה סביבה `ConnectionStrings__Default`. אם מוסיפים אימות — ה-secret במשתנה סביבה בלבד.
- **SQL:** EF Core עם פרמטרים בלבד. אין שאילתות המחוברות במחרוזות, ואין `FromSqlRaw` עם קלט משתמש.
- **הרשאות:** כל פעולות הכתיבה מוגנות ב-`[Authorize]` עם בדיקת `member_type = 'parent'`.
- **CORS** מוגבל ל-origin של הלקוח בלבד.
- **קלט:** הגבל `pageSize` ל-100 לכל היותר; דחה קלט לא תקין ב-400 לפני שהוא מגיע ל-DB.
- **פרטיות:** אין תעודת זהות, אין כתובת, אין תאריך לידה מלא — רק `birth_year`. כל הנתונים בדויים.

## 11. Out of Scope — מה לא לבנות

- אין מערכת התחברות מלאה עם סיסמאות (אלא אם בוחרים בבונוס).
- אין שליחת SMS, מייל או התראות בפועל.
- אין לוח שנה גרפי — טבלאות וסינון בלבד.
- אין ייצוא PDF או אקסל.
- אין ניהול משמרות חול או חגים — יום שישי בלבד.
- אין מנוע שיבוץ אוטומטי או אופטימיזציה — השיבוץ ידני.
- אין דף בית, אין דשבורד גרפי, אין עיצוב מתקדם — פונקציונליות פשוטה ונקייה.
- אין שרת MCP בשלב הזה — הוא נבנה בנפרד.

## 12. Work Order & Verification

בצע לפי הסדר. **אל תעבור לשלב הבא לפני ששלב הנוכחי עובד ומוצגת הבדיקה שלו.**

**שלב 0 — תוכנית.** הצג תוכנית מפורטת: רשימת קבצים, סדר בנייה, ובדיקה לכל שלב. המתן לאישור.

**שלב 1 — מסד נתונים.**
צור `db/schema.sql` עם הטבלאות, האילוצים והאינדקסים, ו-`db/seed.sql` עם נתוני הדגמה (ראה סעיף 13). צור גם `db/readonly_user.sql` שמקים משתמש SQL עם הרשאת `SELECT` בלבד על חמש הטבלאות.
*בדיקה:* הרצת הסקריפטים על מסד נקי ללא שגיאות; `SELECT COUNT(*)` מחזיר 20+ שורות ב-`household_members`; ניסיון `UPDATE household_members SET full_name='x'` עם משתמש הקריאה נכשל בהרשאת הרשאה.

**שלב 2 — אימות והרשאות.**
ממש `AuthService`, `AuthController`, את ה-JWT ואת ה-Middleware.
*בדיקה:* התחברות עם סיסמה נכונה → 200 עם טוקן; סיסמה שגויה → 401; בקשה ללא טוקן ל-endpoint מוגן → 401; ילד שמנסה `POST /api/roles` → 403; `GET /api/auth/me` מחזיר את המשתמש הנכון; **בדוק ששדה `password` לא מופיע באף תשובה** — חפש את המחרוזת בכל התשובות.

**שלב 3 — API: אנשים ותפקידים.**
ממש `MembersController`, `RolesController`, `MemberRolesController` עם ולידציה מלאה.
*בדיקה:* ב-Swagger — יצירה, שליפה, עדכון ומחיקה עובדים; קלט ריק מחזיר 400 עם שגיאה לכל שדה; שם תפקיד כפול מחזיר 409.

**שלב 4 — API: משבצות ושיבוצים.**
ממש `SlotsController` ו-`AssignmentsController`, כולל `AssignmentService` עם שלושת התנאים.
*בדיקה:* חמישה תרחישים חייבים לעבור — (א) שיבוץ תקין → 201; (ב) גיל לא מתאים → 409 `AGE_NOT_ELIGIBLE`; (ג) הסמכה שפגה → 409 `CERTIFICATION_EXPIRED`; (ד) חפיפה בזמן → 409 `TIME_OVERLAP`; (ה) שיבוץ כפול לאותה משבצת → 409. בכל מקרה של 409 — ודא שלא נוצרה רשומה ב-`assignments`.

**שלב 5 — צד לקוח: התחברות, לוח סידור וטופס שיבוץ.**
*בדיקה:* שיבוץ מהמסך עובד; כל אחד מחמשת תרחישי השלב הקודם מוצג בהודעה ברורה עם הסיבה המדויקת; החיפוש והסינון מחזירים תוצאות נכונות.

**שלב 6 — צד לקוח: ניהול תפקידים והאזור האישי.**
*בדיקה:* הסמכה שפגה מסומנת באדום; הוספת הסמכה מעדכנת את `expires_on` נכון; האזור האישי מציג רק את השיבוצים של המשתמש המחובר.

**שלב 7 — בדיקות אוטומטיות.**
כתוב בדיקות xUnit ל-`AssignmentService` שמכסות את חמשת התרחישים מסעיף 3, כולל בדיקה שהרשומה לא נכתבה ב-409.

**שלב 8 — README.**
כתוב `README.md` עם הוראות הרצה מלאות: דרישות מוקדם, הרצת סקריפטי ה-DB, הגדרת משתני סביבה, הרצת ה-API והלקוח, ופקודת הרצת הבדיקות.

## 13. Seed Data

צור נתוני דגמה בדויים לגמרי. אין שמות, טלפונים או פרטים של אנשים אמיתיים.

- **22 אנשים** ב-`household_members`: 4 הורים (2 מהם `is_coordinator`-style מנהלים) ו-18 ילדים בגילים 5–16. שמות פרטיים נפוצים ובדויים.
- **סיסמאות דגמה:** כל 22 החשבונות מקבלים סיסמה זמנית זהה `Demo1234!`, מגובבת ב-BCrypt (WorkFactor 12). הסיסמה מוצהרת ב-README כדמו בלבד — אין בה שימוש בסביבה אמיתית.
- **8 תפקידים** ב-`roles`:
  | שם | min_age | max_age | נדרש | הסמכה | תוקף (חודשים) |
  |---|---|---|---|---|---|
  | סידור בית הכנסת | 6 | NULL | 3 | לא | — |
  | עריכת שולחנות | 8 | NULL | 4 | לא | — |
  | פינוי אשפה | 10 | NULL | 2 | לא | — |
  | שטיפת כלים | 10 | NULL | 3 | לא | — |
  | חימום תבשילים | 12 | NULL | 2 | כן | 6 |
  | הכנת סלטים | 12 | NULL | 2 | כן | 12 |
  | הובלת אוכל | 14 | NULL | 2 | כן | 12 |
  | השגחה על הקטנים | 15 | NULL | 1 | כן | 6 |
- **~50 רשומות** ב-`member_roles`, מתוכן **6 עם `expires_on` בתוך 30 יום** ו-**3 שכבר פג תוקפן** — כדי שהכלל העסקי ייראה בפעולה.
- **4 ימי שישי × 5 משבצות = 20 משבצות** ב-`friday_slots`.
- **~50 שיבוצים** ב-`assignments`, כולל 2–3 מקרים שמתוכננים לחפיפה ולגיל לא מתאים — לצורך בדיקות.

## 14. Output Format

- **בכל שלב:** הצג קוד מלא לקובץ אחד או יותר, ואחריו פסקה קצרה של מה נבנה ואיך לבדוק אותו. אל תסכם קוד בקיצור — כתוב אותו במלואו.
- **בסיום כל שלב:** המתן לאישור או לתיקון לפני המעבר לשלב הבא.
- **כשמשהו לא עובד:** אמור מה נכשל, מה הסיבה, ומה התיקון — לפני שאתה כותב את הקוד המתוקן.
- **אל תמציא** שמות חבילות, מתודות או ממשקים שאינם קיימים. אם אינך בטוח — אמור זאת והצע דרך לוודא.
