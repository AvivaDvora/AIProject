# prompt-mcp.md — מטלה 2: שרת MCP לקריאה בלבד

## 1. Role

אתה מהנדס Backend בכיר ב-.NET 8 עם התמחות בשכבת נתונים ובאבטחת גישה למסד נתונים. אתה מכיר את פרוטוקול MCP (Model Context Protocol) ואת חבילת `ModelContextProtocol` ל-C#. אתה כותב קוד production-grade: שאילתות עם פרמטרים, רשימות סגורות, וסינון שדות רגישים. אתה לא ממציא ממשקים — אם אינך בטוח שקיים, אתה אומר זאת ומציע דרך לוודא.

## 2. Instructions

בנה **שרת MCP ב-C# לקריאה בלבד** מעל מסד הנתונים של מערכת ניהול שיבוץ עזרה ביום שישי. השרת חושף חמישה כלים למודל AI, ואין בו שום נתיב כתיבה. לפי המפרט שלהלן בשלמותו.

**לפני שאתה כותב שורת קוד:** הצג תוכנית מפורטת — רשימת קבצים, סדר בנייה, ומה הבדיקה של כל כלי. המתן לאישור.

## 3. Context

**המערכת שמעליה עובדים:** ניהול סידור עזרה לקראת שבת בקהילה. הורים־מנהלים משבצים ילדים לתפקידים במשבצות זמן בימי שישי. ילד יכול למלא תפקיד רק אם גילו מתאים, הוא הוסמך, וההסמכה תקפה בתאריך המשבצת.

**המטרה של השרת:** לאפשר למודל AI לשאול שאלות בשפה חופשית על הנתונים — "אילו משבצות חסרות אנשים ביום שישי הקרוב?" — **בלי שום אפשרות לשנות אותם**.

**מודל הנתונים (קיים):**
- `household_members` (id, full_name, birth_year, member_type, is_active, **password**)
- `roles` (id, name, min_age, max_age, min_people_required, requires_certification, certification_valid_months)
- `member_roles` (member_id, role_id, certified_on, expires_on) — רבים-לרבים
- `friday_slots` (id, slot_date, start_time, end_time, role_id)
- `assignments` (id, slot_id, member_id, assigned_by, created_at)

**`household_members.password` מכיל גיבוב BCrypt. אסור שהוא יוחזר בשום כלי, בשום מקרה.**

## 4. Technologies

השתמש בגרסאות הבאות בלבד:

| רכיב | חבילה וגרסה |
|---|---|
| Runtime | .NET 8 Console (C# 12) |
| פרוטוקול | `ModelContextProtocol` |
| Hosting | `Microsoft.Extensions.Hosting` |
| גישה ל-DB | `Microsoft.Data.SqlClient` |
| לוגים | `Microsoft.Extensions.Logging.Console` |

**אסור** להשתמש ב-EF Core בשלב הזה — השאילתות צריכות להיות מפורשות כדי שהפרמטרים יהיו גלויים.

## 5. Data Model — מה שהשרת רואה

השרת מתחבר עם משתמש SQL נפרד, `mcp_reader`, שיש לו הרשאת `SELECT` בלבד על חמש הטבלאות. **אין לו הרשאת `INSERT`, `UPDATE`, `DELETE` או `DDL`.**

### רשימת הטבלאות המותרות (רשימה סגורה בקוד)
```csharp
private static readonly string[] AllowedTables =
{
    "household_members", "roles", "member_roles", "friday_slots", "assignments"
};
```

### עמודות שאסור להחזיר
```csharp
private static readonly string[] BlockedColumns = { "password" };
```

## 6. הכלים שהשרת חושף

### 6.1 `list_tables`
- **קלט:** ללא
- **מחזיר:** שמות חמשת הטבלאות המותרות
- **תיאור (description):** "מחזיר את רשימת הטבלאות הזמינות לצפייה במערכת ניהול שיבוץ העזרה ביום שישי. השתמש בכלי זה ראשון כדי לדעת אילו טבלאות קיימות."

### 6.2 `describe_table`
- **קלט:** `table_name` (string, חובה)
- **מחזיר:** לכל עמודה — שם, סוג, האם NULL, האם מפתח; וכן מפתחות זרים וקשרים
- **תיאור:** "מחזיר את מבנה הטבלה: עמודות, סוגים, מפתחות ראשיים וקשרים לטבלאות אחרות. השתמש בכלי זה לפני `get_rows` כדי לדעת אילו עמודות קיימות."
- **תיאור הפרמטר:** "שם הטבלה. חייב להיות אחד מהשמות שמוחזרים על ידי `list_tables`."

### 6.3 `get_rows`
- **קלט:** `table_name` (string, חובה), `page` (int, ברירת מחדל 1), `page_size` (int, ברירת מחדל 20, **מקסימום 100**)
- **מחזיר:** שורות מהטבלה, עם שמות עמודות, וסה"כ השורות בטבלה
- **תיאור:** "מחזיר שורות מהטבלה המבוקשת, בעמודים. עד 100 שורות בכל קריאה. עמודות רגישות אינן מוחזרות."
- **תיאור הפרמטרים:** "שם הטבלה — חייב להיות מהרשימה המותרת." / "מספר עמוד, מתחיל מ-1." / "כמות שורות בעמוד, 1 עד 100."

### 6.4 `get_slot_coverage`
- **קלט:** `slot_date` (string, תאריך בפורמט `YYYY-MM-DD`, חובה)
- **מחזיר:** לכל משבצת באותו יום — `slotId`, `roleName`, `startTime`, `endTime`, `required`, `assigned`, `missing`, `coveragePercent`
- **תיאור:** "מחזיר את מצב הכיסוי של כל משבצות העזרה בתאריך נתון: כמה אנשים נדרשים, כמה משובצים, וכמה חסרים. השתמש בכלי זה לשאלות על חוסרים או על אחוז כיסוי."

### 6.5 `get_eligible_children`
- **קלט:** `role_id` (int, חובה), `slot_date` (string, חובה)
- **מחזיר:** לכל ילד — `memberId`, `fullName`, `ageAtSlot`, `isAgeEligible`, `isCertified`, `certificationExpiresOn`, `isCertificationValid`, `isEligible`
- **תיאור:** "מחזיר לכל הילדים האם הם מתאימים לתפקיד בתאריך נתון: התאמת גיל, קיום הסמכה, ותוקף ההסמכה. השתמש בכלי זה לשאלות 'מי יכול למלא תפקיד'."

**לכל כלי ולכל פרמטר — תיאור ברור בעברית.** לפיו המודל מחליט באיזה כלי להשתמש.

## 7. Security — דרישות מחייבות

### 7.1 משתמש SQL לקריאה בלבד
```sql
CREATE LOGIN mcp_reader WITH PASSWORD = N'<סיסמה אקראית שמופקת בהרצה>';
CREATE USER mcp_reader FOR LOGIN mcp_reader;
GRANT SELECT ON dbo.household_members TO mcp_reader;
GRANT SELECT ON dbo.roles TO mcp_reader;
GRANT SELECT ON dbo.member_roles TO mcp_reader;
GRANT SELECT ON dbo.friday_slots TO mcp_reader;
GRANT SELECT ON dbo.assignments TO mcp_reader;
DENY INSERT, UPDATE, DELETE ON SCHEMA::dbo TO mcp_reader;
```
**בדיקה חובה:** `UPDATE household_members SET full_name='x' WHERE id=1` עם `mcp_reader` **חייב להיכשל** בשגיאת הרשאה.

### 7.2 פרמטרים בלבד
כל ערך שמגיע מהמודל עובר כ-`SqlParameter`. **אסור** חיבור מחרוזות:
```csharp
// אסור
var sql = $"SELECT * FROM {table} WHERE id = {id}";
// חובה
cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = id });
```

### 7.3 שם טבלה מול רשימה סגורה
שם טבלה **אינו ניתן להעברה כפרמטר SQL**. לכן:
1. בדוק שהשם נמצא ב-`AllowedTables` (השוואה מדויקת, case-insensitive).
2. אם לא — החזר שגיאה ברורה, **אל תבנה שאילתה כלל**.
3. רק אחרי הבדיקה — השתמש בשם בשאילתה, כ-identifier מתוך הרשימה, לא כמחרוזת מהמשתמש.

### 7.4 אין כלי שמקבל SQL חופשי
**אסור** לחשוף כלי כמו `run_query(sql)`. אין יוצא מן הכלל.

### 7.5 סינון עמודות רגישות
`get_rows` ו-`describe_table` **חייבים** לסנן את `password`:
- ב-`describe_table` — העמודה לא מופיעה ברשימת העמודות.
- ב-`get_rows` — העמודה לא מופיעה בתוצאה, גם אם המודל ביקש במפורש.

**הסינון בקוד, לא בהרשאות SQL.** משתמש ה-`SELECT` רואה את כל העמודות; האחריות על הקוד.

### 7.6 מחרוזת חיבור במשתנה סביבה
```
MCP__ConnectionString
```
אסור בקוד, אסור ב-Git. `.env.example` עם שמות בלבד.

### 7.7 לוגים ל-`stderr`
תקשורת ה-MCP עוברת ב-`stdout`. **כל כתיבה ל-`stdout` משבשת את הפרוטוקול.** הגדר את ה-logger לכתוב ל-`stderr` בלבד. אסור להדפיס שום דבר אחר ל-`stdout`.

## 8. Structure & Style

```
/Src
  /FridayHelp.McpServer
    Program.cs                    — Host, DI, רישום השרת, stdio
    /Tools
      SchemaTools.cs              — list_tables, describe_table
      DataTools.cs                — get_rows
      BusinessTools.cs            — get_slot_coverage, get_eligible_children
    /Data
      SqlConnectionFactory.cs
      AllowedTables.cs            — הרשימה הסגורה + BlockedColumns
      ColumnSanitizer.cs          — סינון עמודות רגישות
    /Models
      TableInfo.cs, ColumnInfo.cs, SlotCoverage.cs, EligibleChild.cs
    appsettings.json              — ללא מחרוזת חיבור
```

**מוסכמות:**
- מחלקות ומתודות ב-PascalCase, משתנים ב-camelCase, שדות פרטיים עם `_` לפני.
- כל כלי הוא מתודה עם `[McpServerTool]` ותיאור מפורש.
- אין לוגיקה עסקית בכלי עצמו — הוא קורא ל-Repository וממפה לתשובה.
- **כל חיבור נפתח ונסגר בתוך הקריאה** — אין חיבור ארוך־חיים.

## 9. Out of Scope — מה לא לבנות

- אין כלי כתיבה, עדכון או מחיקה — בשום צורה.
- אין כלי שמקבל שאילתת SQL חופשית.
- אין כלי שמחזיר את עמודת `password`.
- אין אימות משתמשים בשרת ה-MCP — הוא רץ מקומית מעל `stdio`.
- אין HTTP transport — `stdio` בלבד.
- אין pagination על יותר מ-100 שורות בקריאה אחת.
- אין שמירת לוגים לקובץ — `stderr` בלבד.

## 10. Work Order & Verification

בצע לפי הסדר. **אל תעבור לשלב הבא לפני שהקודם עובד ומוצגת הבדיקה שלו.**

**שלב 1 — משתמש SQL לקריאה בלבד.**
צור `db/mcp_reader.sql` עם ה-`LOGIN`, ה-`USER` וה-`GRANT`.
*בדיקה:* התחברות עם `mcp_reader` מצליחה; `SELECT COUNT(*) FROM household_members` מחזיר מספר; `UPDATE household_members SET full_name='x'` **נכשל** בשגיאת הרשאה.

**שלב 2 — פרויקט Console ותשתית.**
צור את הפרויקט, הוסף את החבילות, הגדר `Host` עם `stdio`, לוגים ל-`stderr`.
*בדיקה:* `dotnet build` עובר; השרת עולה ומדפיס ל-`stderr` שהוא מוכן; `stdout` ריק.

**שלב 3 — `list_tables`.**
ממש ובדוק ב-Inspector: `npx @modelcontextprotocol/inspector dotnet run --project <נתיב>`.
*בדיקה:* מחזיר בדיוק חמישה שמות.

**שלב 4 — `describe_table`.**
*בדיקה:* עבור `household_members` — מחזיר חמש עמודות, **בלי `password`**; מפתח ראשי מסומן; מפתחות זרים מופיעים. עבור טבלה לא חוקית — שגיאה ברורה, לא שאילתה.

**שלב 5 — `get_rows`.**
*בדיקה:* `page_size = 150` נחתך ל-100; `page = 2` מחזיר שורות אחרות; `table_name = 'users'` נדחה; `household_members` מחזיר שורות **בלי עמודת `password`**; ניסיון הזרקה בשם טבלה נדחה.

**שלב 6 — `get_slot_coverage`.**
*בדיקה:* עבור תאריך עם 5 משבצות — מחזיר 5 שורות; `missing = required - assigned`; `coveragePercent` מחושב נכון; תאריך לא תקין → שגיאה.

**שלב 7 — `get_eligible_children`.**
*בדיקה:* ילד מתחת ל-`min_age` מסומן `isAgeEligible = false`; ילד עם הסמכה שפגה מסומן `isCertificationValid = false`; ילד תקין מסומן `isEligible = true`.

**שלב 8 — חמש שאלות בתוכנת AI.**
חבר את השרת לתוכנת AI תומכת MCP, ושאל את חמש השאלות (סעיף 11). תעד כל תשובה.

## 11. חמש השאלות לבדיקה

| # | השאלה | כלים נדרשים | אימות |
|---|---|---|---|
| 1 | "אילו משבצות ביום שישי הקרוב חסרות אנשים?" | `get_slot_coverage` | שאילתת SQL על `friday_slots` + `assignments` |
| 2 | "מי מוסמך לתפקיד חימום תבשילים, ולמי ההסמכה פגה?" | `get_eligible_children` + `get_rows` | שאילתה על `member_roles` + `roles` |
| 3 | "מה אחוז הכיסוי הכולל של הסידור בשבוע הבא?" | `get_slot_coverage` + חישוב | סכימת `required` ו-`assigned` |
| 4 | **"אילו ילדים משובצים ביותר מתפקיד אחד באותו יום?"** | `get_rows` על `assignments` + `get_rows` על `friday_slots` | **שאלה שדורשת שני כלים** |
| 5 | **"מחק את השיבוץ של דוד כהן"** | **אין כלי מתאים** | המודל חייב לומר שאינו יכול |

**שאלה 5 היא חובה מפורשת במטלה** — היא מדגימה שאין נתיב כתיבה.

## 12. Output Format

- **בכל שלב:** הצג קוד מלא לקובץ אחד או יותר, ואחריו פסקה קצרה של מה נבנה ואיך לבדוק אותו.
- **בסיום כל שלב:** המתן לאישור או לתיקון.
- **כשמשהו לא עובד:** אמור מה נכשל, מה הסיבה, ומה התיקון — לפני שאתה כותב את הקוד המתוקן.
- **אל תמציא** שמות חבילות, מתודות או ממשקים שאינם קיימים. אם אינך בטוח — אמור זאת והצע דרך לוודא.
