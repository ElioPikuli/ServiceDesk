import type { TicketPriority, TicketStatus } from '../api/types'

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
    customerTicket: 'הפנייה שלי',
    login: 'כניסת צוות',
    changePassword: 'החלפת סיסמה',
    tickets: 'פניות',
    ticket: 'פנייה',
    users: 'משתמשים',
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

  priority: {
    Low: 'נמוכה',
    Normal: 'רגילה',
    High: 'גבוהה',
  } satisfies Record<TicketPriority, string>,
}
