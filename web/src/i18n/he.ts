import type { TicketCategory, TicketPriority, TicketStatus } from '../api/types'

// All interface text lives here, so another language can be added later.
export const he = {
  appName: 'ServiceDesk',

  common: {
    loading: 'טוען…',
    tryAgain: 'ניסיון נוסף',
    skipToContent: 'דילוג לתוכן',
    optional: 'לא חובה',
    underConstruction: 'העמוד הזה עדיין בבנייה.',
  },

  pages: {
    newTicket: 'פתיחת פנייה',
    ticketSent: 'הפנייה התקבלה',
    customerTicket: 'הפנייה שלי',
    login: 'כניסת צוות',
    changePassword: 'החלפת סיסמה',
    tickets: 'פניות',
    ticket: 'פנייה',
    users: 'משתמשים',
  },

  newTicket: {
    intro: 'נשמח לעזור. צריך למלא את כל השדות.',
    name: 'שם מלא',
    phone: 'טלפון',
    phoneHint: 'כדי שנוכל לעדכן אותך כשיש תשובה',
    email: 'אימייל',
    category: 'סוג הפנייה',
    chooseCategory: 'בחירה מהרשימה',
    subject: 'נושא',
    subjectHint: 'משפט קצר, למשל: ההליכון נעצר באמצע אימון',
    description: 'תיאור',
    send: 'שליחת הפנייה',
    sending: 'שולח…',
  },

  fieldErrors: {
    required: 'צריך למלא את השדה הזה.',
    choose: 'צריך לבחור מהרשימה.',
    phone: 'מספר הטלפון לא תקין. לדוגמה: 050-1234567',
    email: 'כתובת האימייל לא תקינה. לדוגמה: name@example.com',
    invalid: 'הערך הזה לא תקין.',
    tooLong: (limit: number, length: number) =>
      `הטקסט ארוך מדי: ${length.toLocaleString('he-IL')} תווים, והמותר הוא ${limit.toLocaleString('he-IL')}.`,
  },

  ticketSent: {
    number: (number: number) => `מספר הפנייה: ${number}`,
    keepLink: 'חשוב לשמור את הקישור לפנייה',
    why: 'רק דרך הקישור אפשר לראות את התשובה שלנו ולהגיב. הוא לא נשלח באימייל.',
    lost: 'אם הקישור הלך לאיבוד, אפשר לבקש מאיתנו קישור חדש.',
    link: 'הקישור הפרטי שלך',
    copy: 'העתקת הקישור',
    copied: 'הקישור הועתק. כדאי לשמור אותו, למשל בהודעה לעצמך.',
    copyFailed: 'ההעתקה לא הצליחה. אפשר לסמן את הקישור ולהעתיק אותו ידנית.',
    open: 'מעבר לפנייה',
  },

  customerTicket: {
    title: (number: number) => `פנייה ${number}`,
    badLink: 'הקישור לא תקין, או שהוחלף בקישור חדש. אפשר לבקש מאיתנו קישור חדש.',
    conversation: 'השיחה',
    you: 'ההודעה שלך',
    team: 'צוות השירות',
    reply: 'התגובה שלך',
    send: 'שליחה',
    sending: 'שולח…',
    sent: 'התגובה נשלחה.',
    closedWhileWriting: 'הפנייה נסגרה, ולכן התגובה לא נשלחה. אפשר להעתיק את הטקסט ולפתוח פנייה חדשה.',
    openNew: 'פתיחת פנייה חדשה',
    explanation: {
      New: 'קיבלנו את הפנייה ועוד לא התחלנו לטפל בה.',
      InProgress: 'אנחנו מטפלים בפנייה.',
      WaitingForCustomer: 'אנחנו מחכים לתגובה שלך.',
      Resolved: 'סיימנו לטפל בפנייה. אם משהו עדיין לא בסדר, אפשר להגיב כאן והיא תיפתח שוב.',
      Closed: 'הפנייה סגורה, ולכן אי אפשר להגיב.',
    } satisfies Record<TicketStatus, string>,
  },

  staff: {
    navigation: 'תפריט צוות',
    logout: 'יציאה',
  },

  notFound: {
    title: 'העמוד לא נמצא',
    text: 'ייתכן שהכתובת שגויה או שהעמוד הוסר.',
    home: 'לפתיחת פנייה חדשה',
    staffHome: 'לרשימת הפניות',
  },

  forbidden: {
    title: 'אין הרשאה',
    text: 'העמוד הזה פתוח למנהלים בלבד.',
  },

  crash: {
    title: 'משהו השתבש',
    text: 'אירעה תקלה בהצגת העמוד. אפשר לטעון אותו מחדש.',
    reload: 'טעינה מחדש',
  },

  errors: {
    network: 'אין חיבור לשרת. כדאי לבדוק את החיבור לאינטרנט ולנסות שוב.',
    invalid: 'חלק מהפרטים לא תקינים. כדאי לבדוק אותם ולנסות שוב.',
    loggedOut: 'צריך להיכנס מחדש כדי להמשיך.',
    forbidden: 'אין לך הרשאה לפעולה הזו.',
    notFound: 'לא מצאנו את מה שחיפשת.',
    conflict: 'הפרטים השתנו בינתיים. צריך לטעון אותם מחדש ולנסות שוב.',
    tooLarge: 'הטקסט ארוך מדי.',
    server: 'אירעה תקלה בשרת. אפשר לנסות שוב בעוד כמה דקות.',
    tooMany: (minutes: number) =>
      minutes <= 1
        ? 'נשלחו יותר מדי בקשות. אפשר לנסות שוב בעוד דקה.'
        : `נשלחו יותר מדי בקשות. אפשר לנסות שוב בעוד ${minutes} דקות.`,
  },

  status: {
    New: 'חדשה',
    InProgress: 'בטיפול',
    WaitingForCustomer: 'ממתינה ללקוח',
    Resolved: 'טופלה',
    Closed: 'סגורה',
  } satisfies Record<TicketStatus, string>,

  category: {
    Repair: 'תיקון',
    Return: 'החזרה',
    Warranty: 'אחריות',
    Delivery: 'משלוח',
    Order: 'הזמנה',
    Other: 'אחר',
  } satisfies Record<TicketCategory, string>,

  priority: {
    Low: 'נמוכה',
    Normal: 'רגילה',
    High: 'גבוהה',
  } satisfies Record<TicketPriority, string>,
}
