import type { ApiErrorBody } from '../types';

/** Hebrew message per server error code. */
const CODE_MESSAGES: Record<string, string> = {
  INVALID_CREDENTIALS: 'שם משתמש או סיסמה שגויים',
  FORBIDDEN: 'אין הרשאה לביצוע הפעולה',
  UNAUTHORIZED: 'נדרשת התחברות',
  VALIDATION_ERROR: 'יש שגיאות בשדות הטופס',
  WRONG_CURRENT_PASSWORD: 'הסיסמה הנוכחית שגויה',
  AGE_NOT_ELIGIBLE: 'גיל לא מתאים לתפקיד',
  CERTIFICATION_MISSING: 'אין הסמכה לתפקיד',
  CERTIFICATION_EXPIRED: 'ההסמכה פגה',
  TIME_OVERLAP: 'חפיפה בזמן עם שיבוץ אחר',
  ALREADY_ASSIGNED: 'האדם כבר משובץ למשבצת זו',
  MEMBER_HAS_ASSIGNMENTS: 'לא ניתן למחוק אדם שיש לו שיבוצים',
  ROLE_IN_USE: 'לא ניתן למחוק תפקיד שיש לו משבצות או הסמכות',
  SLOT_HAS_ASSIGNMENTS: 'לא ניתן למחוק משבצת שיש לה שיבוצים',
  ROLE_NAME_EXISTS: 'שם התפקיד כבר קיים',
  CERTIFICATION_EXISTS: 'האדם כבר מוסמך לתפקיד זה',
  MEMBER_NOT_FOUND: 'האדם לא נמצא',
  ROLE_NOT_FOUND: 'התפקיד לא נמצא',
  SLOT_NOT_FOUND: 'המשבצת לא נמצאה',
  ASSIGNMENT_NOT_FOUND: 'השיבוץ לא נמצא',
  CERTIFICATION_NOT_FOUND: 'ההסמכה לא נמצאה',
  INTERNAL_ERROR: 'שגיאה פנימית בשרת',
};

export class ApiError extends Error {
  readonly code: string;
  readonly status: number;
  readonly details: Record<string, unknown> | null;
  readonly serverMessage: string;

  constructor(status: number, body: ApiErrorBody) {
    super(CODE_MESSAGES[body.code] ?? body.message ?? 'שגיאה');
    this.code = body.code;
    this.status = status;
    this.details = body.details ?? null;
    this.serverMessage = body.message;
  }

  /** A precise, user-facing explanation of the rejection. */
  get explanation(): string {
    const base = CODE_MESSAGES[this.code];

    if (this.code === 'AGE_NOT_ELIGIBLE' && this.details) {
      const age = this.details.memberAge;
      const min = this.details.minAge;
      const max = this.details.maxAge;
      const maxText = max === null || max === undefined ? 'ללא הגבלה' : String(max);
      return `גיל ${String(age)} — התפקיד דורש ${String(min)}+ (מקסימום: ${maxText})`;
    }

    if (this.code === 'CERTIFICATION_EXPIRED' && this.details?.expiresOn) {
      return `ההסמכה פגה ב-${String(this.details.expiresOn)}`;
    }

    if (this.code === 'TIME_OVERLAP' && this.details) {
      return `חפיפה עם משבצת ${String(this.details.conflictingStartTime)}–${String(this.details.conflictingEndTime)}`;
    }

    if (this.code === 'CERTIFICATION_MISSING') {
      return 'אין הסמכה לתפקיד זה';
    }

    return base ?? this.serverMessage ?? 'שגיאה';
  }
}
