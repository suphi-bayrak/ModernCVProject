namespace ModernCVProject.Domain;

public enum PublishStatus { Draft, Published }

public enum ProjectCategory { Enterprise, ECommerce, Healthcare, Personal }

public enum SkillLevel { Experienced, Familiar }

public enum EducationType { Degree, Certificate, Language }

public enum MessageStatus { New, Read, Replied }

/// <summary>Yönetici her şeyi, Editör içeriği yönetir. İzleyici yalnızca görür.</summary>
public enum UserRole { Admin, Editor, Viewer }

/// <summary>Asistanın yanıt dili: sayfanın dili veya sorunun yazıldığı dil.</summary>
public enum AnswerLanguage { Page, Question }
