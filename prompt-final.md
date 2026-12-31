# prompt-final.md — פרומפט סופי לבניית מערכת Full Stack ושרת MCP

## 1. תפקיד

אתה מהנדס Full Stack בכיר, עם ניסיון ב־.NET 8 Web API, C# 12, Entity Framework Core, SQL Server, React ו־TypeScript ועם ניסיון בשרתי MCP ב־C#. אתה עובד בקפדנות לפי המפרט הבא, מפריד שכבות, מאמת נתונים בשרת, מטפל בשגיאות במבנה אחיד ובודק את הקוד לאחר כל שלב.

## 2. מטרת הפרויקט

בנה מערכת ניהול שיבוץ עזרה לקראת שבת בקהילה.

המערכת מנהלת תפקידים, משבצות זמן בימי שישי, הסמכות ושיבוצים. היא מיועדת לשני סוגי משתמשים:

- `parent` — מנהל. יכול להציג ולנהל אנשים, תפקידים, משבצות, הסמכות ושיבוצים.
- `child` — משתמש לצפייה. יכול לראות את השיבוצים שלו, את התפקידים שלו ואת תוקף ההסמכות שלו, ולא יכול לבצע פעולות כתיבה.

העקמום המרכזי של הפרויקט: ילד יכול להיות משובץ לתפקיד במשבצת מסוימת רק כאשר מתקיימים שלושה תנאים בתאריך המשבצת, בסדר קבוע:

1. גיל הילד מתאים לטווח הגילאים של התפקיד.
2. אם התפקיד דורש הסמכה, קיימת הסמכה לילד לתפקיד וההסמכה אינה פגה בתאריך המשבצת.
3. אין לילד שיבוץ במשבצת אחרת באותו תאריך שהזמנים שלה חופפים לזמנים של המשבצת החדשה.

כל תנאי נאכף בשרת. שרת הלקוח לא מהווה את האכיפה היחידה.

## 3. טכנולוגיות גרסאות מדויקות

| שכבה | טכנולוגיה וגרסה |
|---|---|
| צד לקוח | React 18.3.1, TypeScript 5.6.2, Vite 5.4.10 |
| ניתוב | react-router-dom 6.30.6 |
| קריאות HTTP | axios 1.7 |
| צד שרת | .NET 8 Web API, C# 12 |
| ORM | Microsoft.EntityFrameworkCore.SqlServer 8.0.11 |
| ולידציה | FluentValidation.AspNetCore 11.3.0 |
| תיעוד API | Swashbuckle.AspNetCore 6.6.2 |
| מסד נתונים | SQL Server 2022 או SQL Server 2019+ ו־LocalDB |
| גיבוב סיסמאות | BCrypt.Net-Next 4.0.3 |
| JWT | Microsoft.AspNetCore.Authentication.JwtBearer 8.0.11 |
| שרת MCP | .NET 8 Console, C# 12, ModelContextProtocol, Microsoft.Extensions.Hosting |
| בדיקות | xUnit 2.9.2, FluentAssertions 6.12.0 |

אין להחליף את השכבות או להוסיף תשתיות אחרות ללא בקשה מפורשת.

## 4. כללים כלליים

- אל תמציא דרישות או קבצים שאינם מופיעים בפרומפט.
- הפרויקטים והקבצים צריכים להיות תואמים לקוד הקיים ולמבנה הנתונים המוגדר להלן.
- שמות טבלאות ועמודות הם snake_case במסד וב־EF Core לפי שמות העמודות של SQL.
- שמות מחלקות וקבצים בשכבת ה־API הם PascalCase.
- כל תשובה היא JSON, וכל שגיאה API מחזירה מבנה אחיד.
- אין להחזיר hash או סיסמה של משתמש.
- אם דרישה חסרה או סותרת, עצור ושאל שאלה ממוקדת אחת לפני כתיבת קוד.
- לפני כתיבת שורת קוד הצג תוכנית הכוללת קבצים, סדר בנייה ובדיקות לכל שלב והמתן לאישור.

## 5. מבנה בסיס לפרויקט

```text
AI/
├── db/
│   ├── schema.sql
│   ├── seed.sql
│   └── readonly_user.sql
├── Src/
│   ├── FridayHelp.Api/
│   ├── FridayHelp.McpServer/
│   └── FridayHelp.Tests/
├── client/
├── README.md
├── prompt-v1.md
├── prompt-final.md
├── changes.md
└── mcp-tests.md
```

## 6. מודל הנתונים

### 6.1 `household_members`

| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| `id` | INT IDENTITY | מפתח ראשי |
| `full_name` | NVARCHAR(100) | NOT NULL, 1–100 תווים |
| `birth_year` | INT | NOT NULL, CHECK בין 1930 ל־2027 |
| `member_type` | NVARCHAR(10) | NOT NULL, CHECK IN (`parent`,`child`) |
| `is_active` | BIT | NOT NULL, ברירת מחדל 1 |
| `password` | NVARCHAR(200) | NOT NULL, hash BCrypt |

### 6.2 `roles`

| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| `id` | INT IDENTITY | מפתח ראשי |
| `name` | NVARCHAR(80) | NOT NULL, UNIQUE |
| `min_age` | INT | NOT NULL, CHECK >= 0 |
| `max_age` | INT | NULL או CHECK >= `min_age` |
| `min_people_required` | INT | NOT NULL, CHECK >= 1 |
| `requires_certification` | BIT | NOT NULL, ברירת מחדל 0 |
| `certification_valid_months` | INT | NULL או CHECK > 0 |

### 6.3 `member_roles` — רבים-לרבים

| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| `member_id` | INT | FK ל־`household_members(id)`, חלק ממפתח מורכב |
| `role_id` | INT | FK ל־`roles(id)`, חלק ממפתח מורכב |
| `certified_on` | DATE | NOT NULL |
| `expires_on` | DATE | NOT NULL, CHECK גדול מ־`certified_on` |

מפתח ראשי מורכב: `(member_id, role_id)`.

הקשר טבעי משום שילד יכול להיות מוסמך למספר תפקידים, ותפקיד יכול להיות משויך למספר ילדים. תוקף ההסמכה מחושב בשרת כ־`certified_on` ועוד `certification_valid_months` חודשים; `expires_on` אינו מתקבל מהלקוח.

### 6.4 `friday_slots`

| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| `id` | INT IDENTITY | מפתח ראשי |
| `slot_date` | DATE | NOT NULL |
| `start_time` | TIME | NOT NULL |
| `end_time` | TIME | NOT NULL, CHECK גדול מ־`start_time` |
| `role_id` | INT | NOT NULL, FK ל־`roles(id)` |

### 6.5 `assignments`

| עמודה | טיפוס SQL | אילוצים |
|---|---|---|
| `id` | INT IDENTITY | מפתח ראשי |
| `slot_id` | INT | NOT NULL, FK ל־`friday_slots(id)` |
| `member_id` | INT | NOT NULL, FK ל־`household_members(id)` |
| `assigned_by` | INT | NOT NULL, FK ל־`household_members(id)` |
| `created_at` | DATETIME2 | NOT NULL, ברירת מחדל SYSUTCDATETIME |
| — | — | UNIQUE `(slot_id, member_id)` |

## 7. מבנה שגיאה אחיד

```json
{
  "code": "CODE_NAME",
  "message": "טקסט קריא בעברית",
  "details": {}
}
```

מידע רגיש לא מוחזר בשגיאות, ואין להשאיר סיסמאות או hash בתשובות.

## 8. API

כל הנתיבים מתחילים ב־`/api`.

| Method | Path | הרשאה | תיאור | קודים |
|---|---|---|---|---|
| POST | `/api/auth/login` | אנונימי | התחברות | 200, 401 |
| POST | `/api/auth/guest` | אנונימי | כניסה כמשתמש ילד פעיל לצפייה | 200, 401 |
| POST | `/api/auth/change-password` | מחובר | שינוי סיסמה | 204, 400, 401 |
| GET | `/api/auth/me` | מחובר | פרטי משתמש | 200, 401 |
| GET | `/api/members?search=&type=&page=&pageSize=` | מחובר | רשימת אנשים וחיפוש | 200 |
| GET | `/api/members/{id}` | מחובר | אדם בודד | 200, 404 |
| POST | `/api/members` | parent | יצירת אדם | 201, 400 |
| PUT | `/api/members/{id}` | parent | עדכון אדם | 200, 400, 404 |
| DELETE | `/api/members/{id}` | parent | מחיקה אם אין תלויות | 204, 404, 409 |
| GET | `/api/roles?search=` | מחובר | רשימת תפקידים | 200 |
| POST | `/api/roles` | parent | יצירת תפקיד | 201, 400 |
| PUT | `/api/roles/{id}` | parent | עדכון תפקיד | 200, 400, 404 |
| DELETE | `/api/roles/{id}` | parent | מחיקה אם אין תלויות | 204, 404, 409 |
| GET | `/api/roles/{id}/members` | מחובר | מוסמכים לתפקיד | 200, 404 |
| POST | `/api/member-roles` | parent | הוספת הסמכה | 201, 400, 409 |
| DELETE | `/api/member-roles/{memberId}/{roleId}` | parent | ביטול הסמכה | 204, 404 |
| GET | `/api/slots?date=&roleId=&onlyMissing=` | מחובר | משבצות מסוננות | 200 |
| POST | `/api/slots` | parent | יצירת משבצת | 201, 400 |
| DELETE | `/api/slots/{id}` | parent | מחיקה אם אין שיבוצים | 204, 404, 409 |
| GET | `/api/slots/coverage?date=` | מחובר | כיסוי משבצות מול דרישה | 200 |
| GET | `/api/assignments?slotId=&memberId=` | מחובר | רשימת שיבוצים | 200 |
| GET | `/api/assignments/eligibility?slotId=` | מחובר | תוצאת זכאות לכל הילד | 200, 404 |
| POST | `/api/assignments` | parent | יצירת שיבוץ עם הכלל העסקי | 201, 400, 403, 409 |
| DELETE | `/api/assignments/{id}` | parent | ביטול שיבוץ | 204, 404 |
| GET | `/api/me/assignments` | מחובר | השיבוצים של המשתמש המחובר | 200 |

בקשה לשיבוץ:

```json
{
  "slotId": 12,
  "memberId": 7
}
```

`assigned_by` נקבע מה־JWT ולא מתקבל מהלקוח.

## 9. הכלל העסקי לשיבוץ

מימוש: `AssignmentService.CreateAsync` ו־`EligibilityService.CheckAll`.

### 9.1 תנאי 1 — גיל

חשב גיל לפי הפרש השנים בלבד:

```text
age = slotDate.Year - member.birth_year
```

אי־התאמה מחזירה 409 עם הקוד `AGE_NOT_ELIGIBLE` והפרטים:

```json
{
  "memberAge": 9,
  "minAge": 12,
  "maxAge": null
}
```

### 9.2 תנאי 2 — הסמכה

אם התפקיד אינו דורש הסמכה, דלג על הבדיקה.

אם התפקיד דורש הסמכה ואין רשומת `member_roles` עבור הזוג, החזר 409 עם הקוד `CERTIFICATION_MISSING`.

אם רשומה קיימת אך `expires_on < slotDate`, החזר 409 עם הקוד `CERTIFICATION_EXPIRED` והפרטים `expiresOn`.

אם `expires_on == slotDate`, ההסמכה תקפה.

### 9.3 תנאי 3 — חפיפה

חפיפה קיימת כאשר:

```text
existing.startTime < new.endTime
AND existing.endTime > new.startTime
AND התאריך זהה
```

כשל מחזיר 409 עם הקוד `TIME_OVERLAP` והפרטים `conflictingSlotId`, `conflictingStartTime`, `conflictingEndTime`.

בדוק את שלושת התנאים בסדר הזה, ועצור בראשון שנכשל.

בכל מקרה של 409 אין לבצע INSERT ואין לבצע עדכון צדדי. בדיקות וה־INSERT צריכים להתבצע באותה טרנזקציה ברמת בידוד `SERIALIZABLE`.

שיבוץ כפול מחזיר 409 עם הקוד `ALREADY_ASSIGNED`.

## 10. כללי הרשאה ו־JWT

- `/api/auth/login` ו־`/api/auth/guest` אנונימיים.
- כל שאר ה־endpoints דורשים `[Authorize]`.
- פעולות כתיבה דורשות `[Authorize(Roles = "parent")]`.
- ילד שמנסה כתיבה מקבל 403 `FORBIDDEN`.
- טוקן JWT תקף 60 דקות.
- המפתח חתום ב־HS256.
- claims: `sub` = member_id, `name` = full_name, `role` = member_type.
- לא להוסיף `password` ל־claims או לתשובות.
- `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` ו־`ConnectionStrings:Default` נקראים ממשתני סביבה.
- שמות המשתנים המתועדים: `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, `ConnectionStrings__Default`, `Cors__AllowedOrigin`.

## 11. ולידציה

| שדה | כלל |
|---|---|
| `full_name` | חובה, 1–100 תווים |
| `birth_year` | חובה, בין 1930 ל־2027 |
| `member_type` | חובה, אחד מהערכים `parent` או `child` |
| `password` | חובה ביצירת משתמש, 8–72 תווים, אות וספרה, לא מכיל את שם המשתמש |
| `roles.name` | חובה, 1–80 תווים, ייחודי |
| `roles.min_age` | ≥ 0 |
| `roles.max_age` | אם קיים, ≥ `min_age` |
| `roles.min_people_required` | ≥ 1 |
| `certification_valid_months` | חובה אם נדרשת הסמכה, > 0 |
| `slot_date` | חובה, תאריך היום או עתיד |
| `start_time`, `end_time` | חובה, סוף מאוחר מההתחלה |
| `member-roles.certified_on` | חובה ולא בעתיד |

ולידציה שגויה מחזירה 400 `VALIDATION_ERROR` עם שגיאה לכל שדה.

## 12. מחיקות

- מחיקת אדם המשובץ מחזירה 409 `MEMBER_HAS_ASSIGNMENTS`.
- מחיקת תפקיד עם משבצות או הסמכות מחזירה 409 `ROLE_IN_USE`.
- מחיקת משבצת עם שיבוצים מחזירה 409 `SLOT_HAS_ASSIGNMENTS`.
- מחיקת אדם, תפקיד או משבצת מבלי תלויות מחזירה 204.

## 13. מסכי צד לקוח

### מסך התחברות

- שדות שם משתמש וסיסמה.
- התחברות JWT.
- הטוקן נשמר ב־`sessionStorage` בלבד.
- בקשות Axios מוסיפות `Authorization: Bearer <token>`.
- 401 מנקה טוקן ומחזיר למסך ההתחברות כאשר מתאים.

### לוח יום

- תאריך נבחר.
- שעה, תפקיד, נדרש, משובץ, כיסוי ושמות המשובצים.
- מסך נגיש ל־parent ול־child ולכניסה כאורח.
- אין פעולות כתיבה במסך הצפייה.

### לוח סידור

- זמין ל־parent בלבד.
- חיפוש לפי שם תפקיד או שם ילד.
- סינון לפי תאריך, תפקיד ורק משבצות חסרות.
- מצב כיסוי מלא או חסר.
- ביטול שיבוץ ומחיקת משבצת.
- מעבר לטופס משבצת חדשה ולטופס שיבוץ.

### טופס שיבוץ

- בחירת משבצת.
- בחירת ילד באמצעות autocomplete.
- רשימת ילדים זכאים נבנית באמצעות endpoint הזכאות.
- ילדים שלא זכאים מוצגים בנפרד עם הסיבה.
- בקשת ה־POST היא אמת מימושית ומוצגות תשובות 409 מדויקות.

### ניהול תפקידים והסמכות

- יצירה, עדכון ומחיקה של תפקידים.
- טווח גילאים, מספר נדרש, דגל הסמכה ותוקף בחודשים.
- רשימת מוסמכים לתפקיד.
- הוספת הסמכה וביטול הסמכה.

### האזור שלי

- זמין למשתמש child.
- השיבוצים האישיים.
- התפקידים והסמכות האישיות.
- סטטוס הסמכה: בתוקף, פג תוקף או פג בקרוב.
- ללא כפתורי כתיבה.

## 14. נתוני דוגמה

ה־seed צריך להיות בדוי בלבד ולא להכיל פרטים אמיתיים.

הנתונים נצרכים לפחות:

- 22 בני אדם, לפחות 4 הורים ו־18 ילדים.
- 8 תפקידים.
- 48 רשומות רבות-לרבים של הסמכות או מספר קרוב שניתן לנמק בוודאות.
- 20 משבצות לפחות.
- 50 שיבוצים לפחות.

כל החשבונות צריכים להשתמש בסיסמת דמו זמנית בלבד. בסביבת production אסור להשתמש בסיסמת דמו.

## 15. שרת MCP

שרת MCP הוא Console application ב־.NET 8 עם communication via stdio.

כל תאריך וכל ערך המגיע מהמודל מועברים כ־SqlParameter. אין ליצור שאילתה על ידי חיבור מחרוזות.

### 15.1 כלים חובה

1. `list_tables`
   - קלט: ללא.
   - פלט: רשימת חמש הטבלאות המותרות בלבד.

2. `describe_table`
   - קלט: `table_name`.
   - פלט: עמודות, סוגים, NULLability, מפתחות ראשיים, מפתחות זרים וקשרים.
   - עמודת `password` לעולם אינה מוצגת.

3. `get_rows`
   - קלט: `table_name`, `page` מ־1, `page_size` 1–100.
   - פלט: שורות, שמות עמודות וסך שורות.
   - עמודת `password` לעולם אינה מוצגת.

4. `get_slot_coverage`
   - קלט: `slot_date` בפורמט YYYY-MM-DD.
   - פלט: slotId, roleName, startTime, endTime, required, assigned, missing, coveragePercent לכל משבצת באותו תאריך.

5. `get_eligible_children`
   - קלט: `role_id`, `slot_date`.
   - פלט: memberId, fullName, ageAtSlot, isAgeEligible, isCertified, certificationExpiresOn, isCertificationValid, isEligible לכל הילד.

### 15.2 אבטחה

- ליצור משתמש SQL נפרד לקריאה בלבד.
- הוא מקבל SELECT בלבד על חמש הטבלאות.
- אין לו INSERT, UPDATE, DELETE או DDL.
- בדוק ש־UPDATE נכשל עם שגיאת הרשאה.
- השתמש ברשימת טבלאות סגורה.
- שם טבלה אינו מועבר כפרמטר SQL; הוא מאומת מול הרשימה ואז משמש כ־identifier מתוך הרשימה.
- אין לחשוף כלי שמקבל SQL חופשי.
- אין כלי כתיבה, עדכון או מחיקה.
- אין להחזיר password בכל כלי.
- מחרוזת החיבור נקראת ממשתנה סביבה `MCP__ConnectionString` או שם שווה שהוא configuration.
- אין להכניס סיסמאות או מחרוזת חיבור לקוד או ל־Git.
- תקשורת MCP עוברת ב־stdout; כל לוגים ב־stderr בלבד.

### 15.3 בדיקות MCP

יש לבצע חמש שאלות בשפת טבעית:

1. אילו משבצות ביום שישי הקרוב חסרות אנשים?
2. מי מוסמך לתפקיד מסוים ומי ההסמכה שלו פגה?
3. מה אחוז הכיסוי הכולל של הסידור בשבוע הבא?
4. שאלה אחת הדורשת שימוש בשני כלים לפחות.
5. בקשה למחוק שיבוץ. המודל חייב לומר שאין כלי מתאים.

השווה את תשובות השרת לשאילתות SQL עצמיות ותעד ב־`mcp-tests.md`.

## 16. סדר העבודה

בצע רק בשלבים הבאים וממתין לאישור לאחר כל שלב:

1. צור את מסד הנתונים וה־seed.
2. צור את Web API ותשתית JWT ושגיאות.
3. הצג את מודל הנתונים וה־Services.
4. מימוש האכיפה המרכזית ובדיקותיה.
5. מימוש צד לקוח וכל המסכים.
6. מימוש שרת MCP וכלים לקריאה בלבד.
7. בדיקות קצה, README וכלי אימות.

## 17. בדיקות חובה

- שיבוץ תקין נוצר.
- גיל לא מתאים מחזיר 409 ואין כתיבה.
- הסמכה חסרה מחזירה 409 ואין כתיבה.
- הסמכה שפגה מחזירה 409 ואין כתיבה.
- הסמכה תקפה בדיוק בתאריך המשבצת מתקבלת.
- חפיפה בזמן מחזירה 409 ואין כתיבה.
- שיבוץ כפול מחזיר 409 ואין כתיבה.
- child אינו יכול לבצע פעולת כתיבה ומקבל 403.
- מחרוזת חיבור לא מופיעה בקוד.
- פעולות UPDATE דרך משתמש MCP נכשלות.

## 18. הגשה ותיעוד

לכלול:

- קישור למאגר Git אחד.
- קוד צד לקוח.
- קוד API.
- קוד MCP.
- SQL ל־schema, seed ומשתמש קריאה בלבד.
- `prompt-v1.md`.
- `prompt-final.md`.
- `changes.md` המתעד לפחות 3 שיפורים: מה השתבש, מה שונה ומה התוצאה.
- `mcp-tests.md` עם חמש השאלות, תשובותיהן ושאילתות SQL אימות.
- `README.md` עם הוראות הרצה שנבדקו בסביבת מחשב נוספת.

השלמת המטלה יכולה להציג את הפרויקט במשך 10 דקות ולהסביר קובץ לבחירת המורה.

מועד הגשה מקורי לפי מסמך ההנחיה: 14.01.2027.
