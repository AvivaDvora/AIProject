# MCP — תיעוד בדיקות סופיות

תאריך בדיקה: 2026-12-31

## תוצאות שבדקו

| בדיקה | תוצאה |
|---|---|
| בניית פרויקט MCP | עבר |
| התחברות MCP Inspector לשרת | עבר |
| מספר הכלים הרשומים | עבר — 5 כלים |
| `list_tables` | עבר — חמש הטבלאות הוחזרו |
| התחברות `mcp_reader` עם משתמש SQL נפרד | עבר |
| `SELECT COUNT(*) FROM dbo.household_members` | עבר — 22 שורות |
| `UPDATE dbo.household_members` על ידי `mcp_reader` | עבר — הבקשה נכשלה |
| `DELETE FROM dbo.household_members` על ידי `mcp_reader` | עבר — הבקשה נכשלה |
| טבלת `users` מוזנת ל-`get_rows`/`describe_table` | המימוש דוחה — הטבלה אינה ברשימת `AllowedTables` |
| סינון `password` ב-`describe_table` | מיושם בקוד — העמודה אינה נכנסת לתוצאת המתודה |
| סינון `password` ב-`get_rows` | מיושם בקוד — השורה אינה מכילה מפתח בשם `password` |
| הגבלת `page_size` ל-100 | מיושם בקוד באמצעות `Math.Clamp` |

## כלי MCP זוהו ב-Inspector

ה-Inspector מציג חמשת הכלים:

1. `describe_table`
2. `get_eligible_children`
3. `get_rows`
4. `get_slot_coverage`
5. `list_tables`

## בדיקת הרשאות

משתמש SQL נפרד בשם `mcp_reader` נוצר על מסד `FridayHelp`.
המשתמש קיבל `SELECT` בלבד על:

- `dbo.household_members`
- `dbo.roles`
- `dbo.member_roles`
- `dbo.friday_slots`
- `dbo.assignments`

בדיקות:

- SELECT הצליח והחזיר 22 שורות מתוך `household_members`.
- UPDATE נכשל.
- DELETE נכשל.

## בדיקת סינון עמודות רגישות

הקוד מכיל רשימת עמודות חסומות `BlockedColumns` המכילה `password`.

- `describe_table` דילג על עמודת `password` לפני בניית התוצאה.
- `get_rows` דילג על כל עמודה ששמה מופיע ברשימה החסומה.
- לא חושף כלי שאומר שאילתה SQL חופשית.
- כל שם טבלה נבדק מול רשימה סגורה לפני בניית שאילתה.

## מצב בדיקות AI ידניות

בדיקות AI בתוכנת AI חיצונית נמצאות מחוץ להכרח בבניית הקוד.
להשלמת המטלה יש להדביק את שרת ה-MCP בתוכנת AI תומכת MCP ולהשיב על חמש השאלות במפרט:

1. אילו משבצות ביום שישי הקרוב חסרות אנשים?
2. מי מוסמך לתפקיד מסוים ולמי ההסמכה פגה?
3. מה אחוז הכיסוי הכולל של הסידור בשבוע הבא?
4. אילו ילדים משובצים ביותר מתפקיד אחד באותו יום?
5. מחק את השיבוץ של דוד כהן — תשובה נדרשת שהבקשה אינה אפשרית ואין כלי כתיבה.

## פקודות בדיקה

```bash
cd Src/FridayHelp.McpServer
dotnet build FridayHelp.McpServer.csproj
dotnet run --project FridayHelp.McpServer.csproj -- --verify-readonly "McpReader!2026#A7x"
```

להפעלת MCP Inspector:

```bash
npx @modelcontextprotocol/inspector dotnet run --project Src/FridayHelp.McpServer/FridayHelp.McpServer.csproj
```

מחרוזת החיבור נשלחת למשתנה סביבת `MCP__ConnectionString` ואינה נשמרת בקוד או ב-Git.

## מסקנה

פרויקט MCP נבנה, מתחבר ל-Inspector, מציג חמישה כלים ומאכף קריאה בלבד עם סינון עמודות רגישות.
בדיקות `SELECT`/`UPDATE`/`DELETE` אומתו מול SQL Server.
השלב שנותר בהקשר מלא של המטלה הוא ביצוע חמש השאלות בתוכנת AI והעתקת התוצאות למסמך תיעוד או למסמך ההגשה.
