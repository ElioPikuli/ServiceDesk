import type { TicketCategory, TicketPriority, TicketStatus, UserRole } from '../api/types'

// All interface text lives here, so another language can be added later.
export const he = {
  appName: 'ServiceDesk',

  common: {
    loading: 'טוען…',
    tryAgain: 'ניסיון נוסף',
    skipToContent: 'דילוג לתוכן',
    optional: 'לא חובה',
    cancel: 'ביטול',
    copyFailed: 'ההעתקה לא הצליחה. אפשר לסמן את הטקסט ולהעתיק אותו ידנית.',
  },

  ago: {
    minutes: (count: number) => (count === 1 ? 'לפני דקה' : count === 2 ? 'לפני שתי דקות' : `לפני ${count} דקות`),
    hours: (count: number) => (count === 1 ? 'לפני שעה' : count === 2 ? 'לפני שעתיים' : `לפני ${count} שעות`),
    days: (count: number) => (count === 1 ? 'לפני יום' : count === 2 ? 'לפני יומיים' : `לפני ${count} ימים`),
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
    phone: 'צריך להזין מספר טלפון בן 10 ספרות. לדוגמה: 0501234567',
    email: 'כתובת האימייל לא תקינה. כותבים אותה באנגלית, לדוגמה: name@example.com',
    invalid: 'הערך הזה לא תקין.',
    passwordTooShort: (min: number) => `הסיסמה צריכה לכלול לפחות ${min} תווים.`,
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

  login: {
    email: 'אימייל',
    password: 'סיסמה',
    submit: 'כניסה',
    refused: 'האימייל או הסיסמה שגויים, או שהחשבון לא זמין. אחרי עשרה ניסיונות שגויים החשבון ננעל לחמש דקות.',
    forgot: 'שכחת את הסיסמה? אפשר לבקש ממנהל המערכת סיסמה זמנית.',
  },

  changePassword: {
    temporary: 'נכנסת עם סיסמה זמנית. כדי להמשיך צריך לבחור סיסמה חדשה.',
    current: 'הסיסמה הנוכחית',
    next: 'סיסמה חדשה',
    rule: 'לפחות 12 תווים. משפט קצר שקל לזכור הוא בחירה טובה.',
    repeat: 'הסיסמה החדשה שוב',
    submit: 'החלפת הסיסמה',
    note: 'ההחלפה תנתק את החשבון מכל מכשיר אחר.',
    wrong: 'הסיסמה הנוכחית שגויה.',
    same: 'הסיסמה החדשה צריכה להיות שונה מהנוכחית.',
    different: 'שתי הסיסמאות החדשות לא זהות.',
  },

  ticketList: {
    search: 'חיפוש לפי מספר, שם או נושא',
    find: 'חיפוש',
    status: 'סטטוס',
    priority: 'עדיפות',
    category: 'סוג',
    assignee: 'באחריות',
    all: 'הכול',
    nobody: 'ללא שיוך',
    clear: 'ניקוי הסינון',
    total: (count: number) => (count === 1 ? 'פנייה אחת' : `${count.toLocaleString('he-IL')} פניות`),
    empty: 'לא נמצאו פניות.',
    waiting: (ago: string) => `מחכה לתשובה מ${ago}`,
    answered: 'אין הודעה שמחכה לתשובה',
    pages: 'עמודים',
    page: (page: number, last: number) => `עמוד ${page} מתוך ${last}`,
    previous: 'הקודם',
    next: 'הבא',
  },

  ticket: {
    title: (number: number) => `פנייה ${number}`,
    back: 'חזרה לרשימה',
    notFound: 'הפנייה לא נמצאה. ייתכן שנמחקה.',
    conversation: 'השיחה',
    write: 'כתיבת תשובה או הערה',
    toCustomer: 'תשובה ללקוח',
    note: 'הערה פנימית',
    replyText: 'התשובה',
    replyHint: 'הלקוח יראה את הטקסט הזה.',
    noteText: 'ההערה',
    noteHint: 'רק הצוות יראה את הטקסט הזה.',
    send: 'שליחה',
    sendAndWait: 'שליחה והמתנה ללקוח',
    sendOnly: 'שליחה בלבד',
    saveNote: 'שמירת ההערה',
    replySent: 'התשובה נשלחה.',
    noteSaved: 'ההערה נשמרה.',
    news: 'נוספו הודעות מאז שפתחת את הפנייה. כדאי לקרוא אותן לפני ששולחים.',
    changedMeanwhile: 'השינוי לא נשמר, כי הפנייה השתנתה בינתיים. טענו אותה מחדש, ואפשר לבדוק מה חדש ולנסות שוב.',
    closed: 'הפנייה סגורה ואי אפשר לשנות אותה.',
    closedWhileWriting: 'הפנייה נסגרה, ולכן הטקסט לא נשלח. אפשר להעתיק אותו.',
    handling: 'טיפול',
    reopen: 'חזרה לטיפול',
    moveTo: {
      New: 'סימון כחדשה',
      InProgress: 'התחלת טיפול',
      WaitingForCustomer: 'המתנה ללקוח',
      Resolved: 'סימון כטופלה',
      Closed: 'סגירת הפנייה',
    } satisfies Record<TicketStatus, string>,
    closeTitle: 'לסגור את הפנייה?',
    closeText: 'אחרי הסגירה אי אפשר להגיב, לשנות או לפתוח אותה שוב.',
    customer: 'הלקוח',
    replaceLink: 'קישור חדש ללקוח',
    replaceLinkConfirm: 'יצירת קישור חדש',
    replaceLinkText: 'הקישור הנוכחי של הלקוח יפסיק לעבוד מיד. את הקישור החדש צריך להעביר ללקוח.',
    newLink: 'הקישור החדש',
    linkCopied: 'הקישור הועתק. עכשיו צריך להעביר אותו ללקוח. הוא מוצג רק עכשיו.',
    delete: 'מחיקת הפנייה',
    deleteTitle: (number: number) => `למחוק את פנייה ${number}?`,
    deleteText: 'הפנייה, ההודעות וההיסטוריה יימחקו לתמיד, והקישור של הלקוח יפסיק לעבוד. אי אפשר לבטל מחיקה.',
    deleteConfirm: 'מחיקה לתמיד',
  },

  history: {
    title: (count: number) => `היסטוריה (${count})`,
    empty: 'עוד לא היו שינויים.',
    customer: 'הלקוח',
    status: (from: string, to: string) => `הסטטוס השתנה מ"${from}" ל"${to}"`,
    priority: (from: string, to: string) => `העדיפות השתנתה מ"${from}" ל"${to}"`,
    assignee: (from: string | null, to: string | null) =>
      to === null
        ? `השיוך אל ${from ?? ''} הוסר`
        : from === null
          ? `הפנייה שויכה אל ${to}`
          : `השיוך עבר מ־${from} אל ${to}`,
    link: 'הקישור של הלקוח הוחלף',
  },

  users: {
    add: 'הוספת משתמש',
    create: 'יצירת המשתמש',
    edit: 'עריכה',
    save: 'שמירה',
    role: 'תפקיד',
    roleHint: 'מנהלים יכולים גם לנהל משתמשים ולמחוק פניות.',
    disabled: 'מושבת',
    temporary: 'סיסמה זמנית',
    disable: 'השבתה',
    enable: 'הפעלה מחדש',
    disableTitle: (name: string) => `להשבית את ${name}?`,
    disableText: 'הגישה תיחסם מיד. פניות שכבר משויכות למשתמש יישארו משויכות אליו עד שישנו את השיוך.',
    reset: 'סיסמה זמנית חדשה',
    resetTitle: (name: string) => `ליצור סיסמה זמנית עבור ${name}?`,
    resetText: 'הסיסמה הנוכחית תפסיק לעבוד, והחשבון ינותק מכל המכשירים.',
    emailTaken: 'האימייל הזה כבר בשימוש, או שהוא לא תקין.',
    lastAdmin: 'השינוי לא נשמר. חייב להישאר לפחות מנהל פעיל אחד.',
    temporaryPassword: 'סיסמה זמנית',
    passwordTitle: (name: string) => `הסיסמה הזמנית של ${name}`,
    passwordText: 'היא מוצגת רק עכשיו. צריך להעביר אותה באופן פרטי, ובכניסה הראשונה תידרש בחירה של סיסמה חדשה.',
    copyPassword: 'העתקת הסיסמה',
    passwordCopied: 'הסיסמה הועתקה.',
    passwordDone: 'סיימתי, אפשר להסתיר',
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

  role: {
    Agent: 'נציג',
    Admin: 'מנהל',
  } satisfies Record<UserRole, string>,

  priorityLabel: (priority: string) => `עדיפות ${priority}`,

  priority: {
    Low: 'נמוכה',
    Normal: 'רגילה',
    High: 'גבוהה',
  } satisfies Record<TicketPriority, string>,
}
