# -*- coding: utf-8 -*-
"""External clients and infrastructure classes."""

from .core import C_SERVICE


def build(m):
    # ------------------------------------------------------------ external clients
    g = m.add_class("GeminiClient", "External", "client",
                    "Google Gemini API - sinh mÃ´ táº£, tÃ³m táº¯t review, chatbot tÆ° váº¥n")
    g.color = C_SERVICE          # explicit requirement: GeminiClient = light green
    for op in [
        ("generateText", "string", [("prompt", "string"), ("model", "string")]),
        ("generateContent", "string", [("prompt", "string"), ("temperature", "double")]),
        ("summarize", "string", [("text", "string")]),
        ("chat", "string", [("messages", "List<string>"), ("context", "string")]),
    ]:
        m.add_op("GeminiClient", op[0], op[1], op[2])

    # ------------------------------------------------------------ infrastructure
    m.add_class("BookStoreDbContext", "Infra", "infra",
                "EF DbContext - Ã¡nh xáº¡ 18 entity, quáº£n lÃ½ transaction")
    for op in [
        ("saveChanges", "int", []),
        ("beginTransaction", "void", []),
        ("commit", "void", []),
        ("rollback", "void", []),
        ("dispose", "void", []),
    ]:
        m.add_op("BookStoreDbContext", op[0], op[1], op[2])
    m.add_attr("BookStoreDbContext", "connectionString", "string", "-")

    m.add_class("GenericRepository<T>", "Infra", "infra",
                "Repository pattern dÃ¹ng chung cho 18 entity")
    for op in [
        ("getById", "T", [("id", "object")]),
        ("getAll", "List<T>", []),
        ("find", "List<T>", [("predicate", "Expression<Func<T,bool>>")]),
        ("add", "T", [("entity", "T")]),
        ("update", "bool", [("entity", "T")]),
        ("delete", "bool", [("entity", "T")]),
        ("query", "IQueryable<T>", []),
    ]:
        m.add_op("GenericRepository<T>", op[0], op[1], op[2])

    m.add_class("UnitOfWork", "Infra", "infra",
                "GÃ³i transaction + repository, Ä‘áº£m báº£o checkout nguyÃªn tá»­")
    for op in [
        ("saveChanges", "int", []),
        ("beginTransaction", "void", []),
        ("commit", "void", []),
        ("rollback", "void", []),
        ("repository", "GenericRepository<T>", [("entityType", "Type")]),
    ]:
        m.add_op("UnitOfWork", op[0], op[1], op[2])

    m.add_class("SessionManager", "Infra", "infra",
                "Bá»c HttpContext.Session: login_acc, user_id, user_role, cart")
    for op in [
        ("get", "object", [("key", "string")]),
        ("set", "void", [("key", "string"), ("value", "object")]),
        ("remove", "void", [("key", "string")]),
        ("clear", "void", []),
        ("getUser", "User"),
        ("setUser", "void", [("user", "User")]),
    ]:
        m.add_op("SessionManager", op[0], op[1], op[2] if len(op) > 2 else [])

    m.add_class("ApiResultFactory", "Infra", "infra",
                "Táº¡o FunctResult / ApiResponse theo báº£ng mÃ£ lá»—i")
    for op in [
        ("success", "ApiResponse<object>", [("data", "object")]),
        ("fail", "ApiResponse<object>", [("errCode", "int"), ("message", "string")]),
        ("notFound", "ApiResponse<object>", [("message", "string")]),
        ("notLogin", "ApiResponse<object>", []),
    ]:
        m.add_op("ApiResultFactory", op[0], op[1], op[2] if len(op) > 2 else [])
    return m

