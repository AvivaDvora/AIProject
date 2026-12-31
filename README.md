# FridayHelp — ניהול שיבוץ עזרה ביום שישי

מערכת Full Stack לניהול סידור העבודה של עזרה לקראת שבת בקהילה: תפקידים, הסמכות,
משבצות זמן ושיבוצים. הכלל המרכזי — ילד יכול למלא תפקיד רק אם גילו מתאים, הוא הוסמך
לתפקיד, וההסמכה טרם פגה **בתאריך המשבצת** — נאכף בשרת.

## מבנה הפרויקט

```
AI/
├── db/
│   ├── schema.sql          — טבלאות, אילוצים, אינדקסים
│   ├── seed.sql            — נתוני דגמה (22 אנשים, 8 תפקידים, 48 הסמכות, 20 משבצות, 52 שיבוצים)
│   └── readonly_user.sql   — משתמש SQL עם SELECT בלבד
├── Src/
│   ├── FridayHelp.Api/     — .NET 8 Web API (EF Core 8, FluentValidation, Swashbuckle, JWT)
│   └── FridayHelp.Tests/   — xUnit + FluentAssertions
└── client/                 — React 18 + TypeScript + Vite 5
```

## דרישות מוקדם

- .NET SDK 8 (הפרויקטים מכוונים ל-`net8.0`)
- Node.js 20+ ו-npm
- SQL Server 2022 (או LocalDB / SQL Server 2019+)
- `sqlcmd` (מגיע עם SQL Server Client Tools)

## 1. מסד הנתונים

הרץ את הסקריפטים לפי הסדר (הקבצים שמורים כ-UTF-8 עם BOM, כדי שעברית תיקרא נכון):

```bash
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i db/schema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i db/seed.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i db/readonly_user.sql
```

אם אתה משתמש בשרת SQL אחר, החלף את `-S "(localdb)\MSSQLLocalDB" -E` בפרטי ההתחברות שלך.

בדיקה:
```bash
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d FridayHelp -Q "SELECT COUNT(*) FROM dbo.household_members"
# -> 22
sqlcmd -S "(localdb)\MSSQLLocalDB" -U FridayHelpReader -P 'ReaderDemo!2026' -d FridayHelp \
  -Q "UPDATE dbo.household_members SET full_name='x' WHERE id=1"
# -> The UPDATE permission was denied ...
```

## 2. משתני סביבה

**אין סודות בקוד או ב-Git.** כל הערכים מגיעים ממשתני סביבה:

| משתנה | תיאור |
|---|---|
| `ConnectionStrings__Default` | מחרוזת החיבור של ה-API |
| `Jwt__Key` | מפתח חתימה HS256, לפחות 32 תווים |
| `Jwt__Issuer` | מנפיק הטוקן |
| `Jwt__Audience` | קהל היעד של הטוקן |
| `Cors__AllowedOrigin` | origin של הלקוח (ברירת מחדל `http://localhost:5173`) |

דוגמה ל-Git Bash (קובץ `Src/FridayHelp.Api/run-dev.sh` מכיל את אותה הגדרה):

```bash
export ConnectionStrings__Default="Server=(localdb)\\MSSQLLocalDB;Database=FridayHelp;Trusted_Connection=True;TrustServerCertificate=True"
export Jwt__Key="dev-only-key-change-me-32-chars-minimum-0001"
export Jwt__Issuer="FridayHelp"
export Jwt__Audience="FridayHelpClient"
```

## 3. הרצת ה-API

```bash
cd Src/FridayHelp.Api
dotnet run
```

ה-API מאזין לפי `Properties/launchSettings.json` (ברירת מחדל `http://localhost:5086`).
Swagger זמין ב-`http://localhost:5086/swagger` (בסביבת Development).

## 4. הרצת הלקוח

```bash
cd client
npm install
npm run dev
```

הלקוח עולה ב-`http://localhost:5173`, ו-Vite מפנה את `/api` ל-`http://localhost:5086`.

## 5. הרצת הבדיקות

```bash
cd Src/FridayHelp.Tests
dotnet test
```

7 בדיקות: שיבוץ תקין, גיל לא מתאים, הסמכה שפגה, הסמכה חסרה, חפיפה בזמן, שיבוץ כפול,
והסמכה שתוקפה מסתיים בדיוק בתאריך המשבצת. בכל מקרה של 409 נבדק שלא נכתבה רשומה.

## 6. חשבונות דגמה

כל 22 החשבונות משתמשים בסיסמה זמנית זהה: `Demo1234!` (מגובבת ב-BCrypt, WorkFactor 12).
**זו סיסמת דמו בלבד — אין להשתמש בה בסביבה אמיתית.**

- הורה־מנהל: `שם מלא 1` … `שם מלא 4` (`member_type = parent`)
- ילדים: `שם מלא 5` … `שם מלא 22` (`member_type = child`)

כל הנתונים בדויים.

## 7. מבנה ה-API

כל הנתיבים תחת `/api`; כל שגיאה מוחזרת במבנה אחיד `{ code, message, details }`.

| Method | Path | תיאור |
|---|---|---|
| POST | `/api/auth/login` | התחברות (מחזיר JWT) |
| POST | `/api/auth/change-password` | שינוי סיסמה |
| GET | `/api/auth/me` | המשתמש המחובר |
| GET/POST/PUT/DELETE | `/api/members` | ניהול אנשים |
| GET/POST/PUT/DELETE | `/api/roles` | ניהול תפקידים |
| GET | `/api/roles/{id}/members` | מוסמכים לתפקיד |
| POST/DELETE | `/api/member-roles` | הסמכה / ביטול הסמכה |
| GET/POST/DELETE | `/api/slots` | משבצות |
| GET | `/api/slots/coverage?date=` | כיסוי מול נדרש |
| GET/POST/DELETE | `/api/assignments` | שיבוצים |
| GET | `/api/assignments/eligibility?slotId=` | זכאות כל הילדים למשבצת (לטופס השיבוץ) |
| GET | `/api/me/assignments` | השיבוצים של המשתמש המחובר |

## 8. כללי הרשאה

- כל פעולות הכתיבה (`POST`/`PUT`/`DELETE`) דורשות `member_type = parent`; ילד מקבל 403.
- כל endpoint למעט `/api/auth/login` דורש `[Authorize]`; בקשה ללא טוקן או עם טוקן פג → 401.
- הטוקן נשמר ב-`sessionStorage` ונשלח כ-`Authorization: Bearer`.
- `assigned_by` ו-`/api/me/assignments` נקבעים מה-`sub` שבטוקן, לא מפרמטר של הלקוח.
