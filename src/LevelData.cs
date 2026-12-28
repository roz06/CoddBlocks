using System.Collections.Generic;

namespace CoddBlock
{
    public static class LevelData
    {
        public const int SchematicWidth = 560;
        public const int SchematicHeight = 340;

        // Builds the curriculum in proficiency order, with several focused levels per stage.
        public static List<BlueprintLevel> GetAllLevels()
        {
            List<BlueprintLevel> levels = new List<BlueprintLevel>
            {
                CreateLevel(0, "BP-01", "SHAPE FIELD GUIDE", "NOVICE",
                    "Learn every ERD symbol by building a small library model.",
                    "RECTANGLE: entity (thing). OVAL: attribute (fact). DIAMOND: relationship (verb). DOUBLE RECTANGLE: weak entity, dependent on another entity. DOUBLE DIAMOND: identifying relationship, linking a weak entity to a strong one. DASHED OVAL: derived/computed attribute. DOUBLE OVAL: multivalued attribute. Connect entities through relationships; attach attributes to entities or relationships.",
                    "Identify every symbol and connect a weak entity through an identifying relationship.", 30,
                    2, 1, 1, 1, 2, 2, 1),
                CreateLevel(1, "BP-02", "FIRST ERD", "NOVICE",
                    "Model a library with MEMBER, BOOK, and LOAN. Use relationships to show how the entities interact.",
                    "An entity is a kind of thing; a relationship names how entities interact. Attributes describe either an entity or a relationship.",
                    "Build a connected library ERD with named entities, relationships, and attributes.", 25,
                    3, 0, 2, 0, 5, 0, 0),
                CreateLevel(2, "BP-03", "CARDINALITY & ATTRIBUTES", "NOVICE",
                    "Model a library checkout process. Show one-to-many and many-to-many patterns, and choose meaningful attributes.",
                    "Cardinality describes how many instances participate. Use labels for keys, and attach derived or multivalued attributes where appropriate.",
                    "Explain the relationship counts and distinguish ordinary, derived, and multivalued attributes.", 32,
                    4, 0, 2, 0, 5, 2, 1),
                CreateLevel(3, "BP-04", "KEYS & JUNCTIONS", "APPRENTICE",
                    "Model a small store. Identify primary and foreign keys, and resolve an M:N association with a junction entity.",
                    "Compare natural, surrogate, candidate, composite, and foreign keys. A junction entity turns an M:N relationship into two 1:M relationships.",
                    "Label key attributes and explain the junction entity's role.", 38,
                    4, 0, 2, 0, 6, 0, 0),
                CreateLevel(4, "BP-05", "WEAK ENTITIES", "APPRENTICE",
                    "Model dependents owned by a strong entity. Use an identifying relationship and total participation for the weak entity.",
                    "A weak entity cannot be uniquely identified on its own. Its identifying relationship connects it to a strong owner; label its partial key.",
                    "Connect a weak entity to a strong entity through an identifying relationship.", 34,
                    2, 1, 1, 1, 5, 0, 0),
                CreateLevel(5, "BP-06", "NORMALIZE A MODEL", "ADEPT",
                    "Model a university domain and separate facts so each attribute belongs in the right place.",
                    "Use functional dependencies and normalization from 1NF through BCNF to reduce duplication and update anomalies.",
                    "Justify a normalized university model and its key relationships.", 42,
                    4, 0, 2, 0, 5, 1, 0),
                CreateLevel(6, "BP-07", "ADVANCED RELATIONSHIPS", "ADEPT",
                    "Represent a domain with a relationship involving three entities, plus a recursive association and relationship attributes.",
                    "Distinguish binary, ternary, and recursive relationships. Model subtype constraints and avoid fan and chasm traps.",
                    "Explain advanced relationship patterns and where their attributes belong.", 44,
                    4, 0, 3, 0, 5, 1, 2),
                CreateLevel(7, "BP-08", "INTEGRITY & HISTORY", "EXPERT",
                    "Design a production model with ownership, history, and integrity rules.",
                    "Choose cascade, restrict, or set-null behavior deliberately. Model audit history, temporal facts, and soft deletion without hiding constraints.",
                    "Defend the integrity and history choices in a production schema.", 48,
                    5, 1, 2, 1, 6, 2, 0),
                CreateLevel(8, "BP-09", "PRODUCTION TRADE-OFFS", "EXPERT",
                    "Model a multi-tenant domain and justify where normalization, denormalization, and hierarchy choices differ.",
                    "Compare relational, document, and graph models; consider EAV, tenant boundaries, migrations, and analytical star or snowflake schemas.",
                    "Balance performance, flexibility, and maintainability in a production design.", 52,
                    6, 0, 3, 0, 6, 1, 2),
                CreateLevel(9, "BP-10", "CANONICAL DATA", "MASTER",
                    "Create a connected enterprise model for canonical data, ownership, and lineage.",
                    "Use master data management and bounded contexts to establish clear ownership and traceable data definitions.",
                    "Explain how canonical definitions and lineage support consistent data.", 56,
                    6, 0, 3, 0, 7, 1, 0),
                CreateLevel(10, "BP-11", "DATA STRATEGY", "MASTER",
                    "Create an enterprise data strategy spanning operational, analytical, and specialized data stores.",
                    "Apply governance, ontology, polyglot persistence, and analytics concepts. Make exceptions explicit and automate schema documentation and drift checks.",
                    "Set standards, justify exceptions, and mentor other modelers.", 60,
                    7, 1, 3, 1, 7, 2, 1)
            };
            PopulateNameBank(levels[0],
                new string[] { "CUSTOMER", "PRODUCT" }, new string[] { "ORDER_LINE" },
                new string[] { "SELLS" }, new string[] { "CONTAINS" },
                new string[] { "CUSTOMER_ID", "PRODUCT_NAME" }, new string[] { "LINE_TOTAL", "ORDER_TOTAL" }, new string[] { "TAGS" },
                new string[] { "CUSTOMER", "SELLS", "PRODUCT", "SELLS", "PRODUCT", "CONTAINS", "ORDER_LINE", "CONTAINS", "CUSTOMER_ID", "CUSTOMER", "PRODUCT_NAME", "PRODUCT", "LINE_TOTAL", "ORDER_LINE", "ORDER_TOTAL", "ORDER_LINE", "TAGS", "PRODUCT" });
            SetExpectedCardinality(levels[0], "CUSTOMER", "SELLS", "M", "1");
            SetExpectedCardinality(levels[0], "PRODUCT", "SELLS", "N", "M");
            SetExpectedCardinality(levels[0], "PRODUCT", "CONTAINS", "M", "1");
            SetExpectedCardinality(levels[0], "ORDER_LINE", "CONTAINS", "1", "M");
            PopulateNameBank(levels[1],
                new string[] { "MEMBER", "BOOK", "LOAN" }, new string[0],
                new string[] { "BORROWS", "INCLUDES" }, new string[0],
                new string[] { "MEMBER_ID", "ISBN", "CHECKOUT_DATE", "MEMBER_NAME", "BOOK_TITLE" }, new string[0], new string[0],
                new string[] { "MEMBER", "BORROWS", "LOAN", "BORROWS", "LOAN", "INCLUDES", "BOOK", "INCLUDES", "MEMBER_ID", "MEMBER", "ISBN", "BOOK", "CHECKOUT_DATE", "LOAN", "MEMBER_NAME", "MEMBER", "BOOK_TITLE", "BOOK" });
            SetExpectedCardinality(levels[1], "MEMBER", "BORROWS", "M", "1");
            SetExpectedCardinality(levels[1], "LOAN", "BORROWS", "1", "M");
            SetExpectedCardinality(levels[1], "LOAN", "INCLUDES", "M", "1");
            SetExpectedCardinality(levels[1], "BOOK", "INCLUDES", "N", "M");
            PopulateNameBank(levels[2],
                new string[] { "MEMBER", "BOOK", "COPY", "LOAN" }, new string[0],
                new string[] { "BORROWS", "CONTAINS" }, new string[0],
                new string[] { "MEMBER_ID", "BOOK_TITLE", "COPY_CODE", "DUE_DATE", "LOAN_ID" },
                new string[] { "OVERDUE_DAYS", "ACTIVE_LOAN_COUNT" }, new string[] { "GENRES" },
                new string[] { "MEMBER", "BORROWS", "LOAN", "BORROWS", "BOOK", "BORROWS", "BOOK", "CONTAINS", "COPY", "CONTAINS", "MEMBER_ID", "MEMBER", "BOOK_TITLE", "BOOK", "COPY_CODE", "COPY", "DUE_DATE", "LOAN", "OVERDUE_DAYS", "LOAN", "GENRES", "BOOK", "LOAN_ID", "LOAN", "ACTIVE_LOAN_COUNT", "MEMBER" });
            SetExpectedCardinality(levels[2], "MEMBER", "BORROWS", "M", "1");
            SetExpectedCardinality(levels[2], "LOAN", "BORROWS", "1", "1");
            SetExpectedCardinality(levels[2], "BOOK", "BORROWS", "N", "M");
            SetExpectedCardinality(levels[2], "BOOK", "CONTAINS", "M", "1");
            SetExpectedCardinality(levels[2], "COPY", "CONTAINS", "1", "M");
            PopulateNameBank(levels[3],
                new string[] { "CUSTOMER", "ORDER", "PRODUCT", "ORDER_LINE" }, new string[0],
                new string[] { "PLACES", "CONTAINS" }, new string[0],
                new string[] { "CUSTOMER_ID", "ORDER_DATE", "PRODUCT_ID", "QUANTITY", "CUSTOMER_NAME", "UNIT_PRICE" }, new string[0], new string[0],
                new string[] { "CUSTOMER", "PLACES", "ORDER", "PLACES", "ORDER", "CONTAINS", "PRODUCT", "CONTAINS", "ORDER_LINE", "CONTAINS", "CUSTOMER_ID", "CUSTOMER", "ORDER_DATE", "ORDER", "PRODUCT_ID", "PRODUCT", "QUANTITY", "ORDER_LINE", "CUSTOMER_NAME", "CUSTOMER", "UNIT_PRICE", "ORDER_LINE" });
            SetExpectedCardinality(levels[3], "CUSTOMER", "PLACES", "M", "1");
            SetExpectedCardinality(levels[3], "ORDER", "PLACES", "1", "M");
            SetExpectedCardinality(levels[3], "ORDER", "CONTAINS", "M", "1");
            SetExpectedCardinality(levels[3], "PRODUCT", "CONTAINS", "N", "M");
            SetExpectedCardinality(levels[3], "ORDER_LINE", "CONTAINS", "1", "N");
            PopulateNameBank(levels[4],
                new string[] { "OWNER", "ACCOUNT" }, new string[] { "DEPENDENT" },
                new string[] { "OWNS" }, new string[] { "IDENTIFIES" },
                new string[] { "OWNER_ID", "ACCOUNT_ID", "DEPENDENT_NAME", "OWNER_NAME", "ACCOUNT_TYPE" }, new string[0], new string[0],
                new string[] { "OWNER", "OWNS", "ACCOUNT", "OWNS", "OWNER", "IDENTIFIES", "DEPENDENT", "IDENTIFIES", "OWNER_ID", "OWNER", "ACCOUNT_ID", "ACCOUNT", "DEPENDENT_NAME", "DEPENDENT", "OWNER_NAME", "OWNER", "ACCOUNT_TYPE", "ACCOUNT" });
            SetExpectedCardinality(levels[4], "OWNER", "OWNS", "M", "1");
            SetExpectedCardinality(levels[4], "ACCOUNT", "OWNS", "1", "M");
            SetExpectedCardinality(levels[4], "OWNER", "IDENTIFIES", "M", "1");
            SetExpectedCardinality(levels[4], "DEPENDENT", "IDENTIFIES", "1", "M");
            PopulateNameBank(levels[5],
                new string[] { "STUDENT", "COURSE", "INSTRUCTOR", "DEPARTMENT" }, new string[0],
                new string[] { "ENROLLS", "OFFERS" }, new string[0],
                new string[] { "STUDENT_ID", "COURSE_CODE", "GRADE", "INSTRUCTOR_ID", "DEPARTMENT_NAME" },
                new string[] { "COURSE_COUNT" }, new string[0],
                new string[] { "STUDENT", "ENROLLS", "COURSE", "ENROLLS", "DEPARTMENT", "OFFERS", "COURSE", "OFFERS", "INSTRUCTOR", "OFFERS", "STUDENT_ID", "STUDENT", "COURSE_CODE", "COURSE", "GRADE", "ENROLLS", "INSTRUCTOR_ID", "INSTRUCTOR", "DEPARTMENT_NAME", "DEPARTMENT", "COURSE_COUNT", "DEPARTMENT" });
            SetExpectedCardinality(levels[5], "STUDENT", "ENROLLS", "M", "1");
            SetExpectedCardinality(levels[5], "COURSE", "ENROLLS", "N", "M");
            SetExpectedCardinality(levels[5], "DEPARTMENT", "OFFERS", "1", "M");
            SetExpectedCardinality(levels[5], "COURSE", "OFFERS", "M", "1");
            SetExpectedCardinality(levels[5], "INSTRUCTOR", "OFFERS", "N", "M");
            PopulateNameBank(levels[6],
                new string[] { "PROFESSOR", "STUDENT", "COURSE", "ROOM" }, new string[0],
                new string[] { "ADVISES", "TEACHES", "ENROLLS" }, new string[0],
                new string[] { "OFFICE", "MAJOR", "CREDITS", "TERM", "COURSE_TITLE" },
                new string[] { "ENROLLMENT_COUNT" }, new string[] { "LANGUAGES", "CERTIFICATIONS" },
                new string[] { "PROFESSOR", "ADVISES", "STUDENT", "ADVISES", "PROFESSOR", "TEACHES", "COURSE", "TEACHES", "ROOM", "TEACHES", "STUDENT", "ENROLLS", "COURSE", "ENROLLS", "OFFICE", "PROFESSOR", "MAJOR", "STUDENT", "CREDITS", "COURSE", "TERM", "ENROLLS", "ENROLLMENT_COUNT", "COURSE", "LANGUAGES", "PROFESSOR", "COURSE_TITLE", "COURSE", "CERTIFICATIONS", "PROFESSOR" });
            SetExpectedCardinality(levels[6], "PROFESSOR", "ADVISES", "M", "1");
            SetExpectedCardinality(levels[6], "STUDENT", "ADVISES", "1", "M");
            SetExpectedCardinality(levels[6], "PROFESSOR", "TEACHES", "M", "1");
            SetExpectedCardinality(levels[6], "COURSE", "TEACHES", "N", "M");
            SetExpectedCardinality(levels[6], "ROOM", "TEACHES", "M", "N");
            SetExpectedCardinality(levels[6], "STUDENT", "ENROLLS", "M", "1");
            SetExpectedCardinality(levels[6], "COURSE", "ENROLLS", "N", "M");
            PopulateNameBank(levels[7],
                new string[] { "COMPANY", "EMPLOYEE", "PROJECT", "MANAGER", "CLIENT" },
                new string[] { "WORK_LOG" }, new string[] { "ASSIGNS", "OWNS" },
                new string[] { "RECORDS" },
                new string[] { "COMPANY_ID", "EMPLOYEE_ID", "PROJECT_CODE", "CLIENT_NAME", "LOG_DATE", "EMPLOYEE_NAME" },
                new string[] { "PROJECT_COST", "ACTIVE_PROJECT_COUNT" }, new string[0],
                new string[] { "EMPLOYEE", "ASSIGNS", "PROJECT", "ASSIGNS", "MANAGER", "ASSIGNS", "COMPANY", "OWNS", "CLIENT", "OWNS", "PROJECT", "OWNS", "EMPLOYEE", "RECORDS", "WORK_LOG", "RECORDS", "COMPANY_ID", "COMPANY", "EMPLOYEE_ID", "EMPLOYEE", "PROJECT_CODE", "PROJECT", "CLIENT_NAME", "CLIENT", "LOG_DATE", "WORK_LOG", "PROJECT_COST", "PROJECT", "ACTIVE_PROJECT_COUNT", "EMPLOYEE", "EMPLOYEE_NAME", "EMPLOYEE" });
            SetExpectedCardinality(levels[7], "EMPLOYEE", "ASSIGNS", "M", "1");
            SetExpectedCardinality(levels[7], "PROJECT", "ASSIGNS", "N", "M");
            SetExpectedCardinality(levels[7], "MANAGER", "ASSIGNS", "1", "N");
            SetExpectedCardinality(levels[7], "COMPANY", "OWNS", "1", "M");
            SetExpectedCardinality(levels[7], "CLIENT", "OWNS", "M", "1");
            SetExpectedCardinality(levels[7], "PROJECT", "OWNS", "N", "M");
            SetExpectedCardinality(levels[7], "EMPLOYEE", "RECORDS", "M", "1");
            SetExpectedCardinality(levels[7], "WORK_LOG", "RECORDS", "1", "M");
            PopulateNameBank(levels[8],
                new string[] { "TENANT", "USER", "PROJECT", "EVENT", "DOCUMENT", "SUBSCRIPTION" }, new string[0],
                new string[] { "OWNS", "HAS", "RECORDS" }, new string[0],
                new string[] { "TENANT_KEY", "PROJECT_ID", "EVENT_TYPE", "DOC_TITLE", "EXPIRES_AT", "SUBSCRIPTION_ID" },
                new string[] { "EVENT_COUNT" }, new string[] { "TAGS", "ALIASES" },
                new string[] { "TENANT", "OWNS", "USER", "OWNS", "PROJECT", "OWNS", "USER", "HAS", "SUBSCRIPTION", "HAS", "PROJECT", "RECORDS", "EVENT", "RECORDS", "DOCUMENT", "RECORDS", "TENANT_KEY", "TENANT", "PROJECT_ID", "PROJECT", "EVENT_TYPE", "EVENT", "DOC_TITLE", "DOCUMENT", "EXPIRES_AT", "SUBSCRIPTION", "EVENT_COUNT", "PROJECT", "TAGS", "DOCUMENT", "ALIASES", "TENANT", "SUBSCRIPTION_ID", "SUBSCRIPTION" });
            SetExpectedCardinality(levels[8], "TENANT", "OWNS", "1", "M");
            SetExpectedCardinality(levels[8], "USER", "OWNS", "M", "1");
            SetExpectedCardinality(levels[8], "PROJECT", "OWNS", "N", "M");
            SetExpectedCardinality(levels[8], "USER", "HAS", "M", "1");
            SetExpectedCardinality(levels[8], "SUBSCRIPTION", "HAS", "N", "M");
            SetExpectedCardinality(levels[8], "PROJECT", "RECORDS", "M", "1");
            SetExpectedCardinality(levels[8], "EVENT", "RECORDS", "N", "M");
            SetExpectedCardinality(levels[8], "DOCUMENT", "RECORDS", "M", "N");
            PopulateNameBank(levels[9],
                new string[] { "CUSTOMER", "PRODUCT", "LOCATION", "ORGANIZATION", "ACCOUNT", "SOURCE_RECORD" }, new string[0],
                new string[] { "DEFINES", "OWNS", "TRACES" }, new string[0],
                new string[] { "CUSTOMER_ID", "PRODUCT_CODE", "LOCATION_CODE", "ACCOUNT_NO", "SOURCE_KEY", "CUSTOMER_NAME", "SOURCE_SYSTEM" },
                new string[] { "RECORD_COUNT" }, new string[0],
                new string[] { "ORGANIZATION", "DEFINES", "CUSTOMER", "DEFINES", "PRODUCT", "DEFINES", "CUSTOMER", "OWNS", "ACCOUNT", "OWNS", "SOURCE_RECORD", "TRACES", "PRODUCT", "TRACES", "LOCATION", "TRACES", "CUSTOMER_ID", "CUSTOMER", "PRODUCT_CODE", "PRODUCT", "LOCATION_CODE", "LOCATION", "ACCOUNT_NO", "ACCOUNT", "SOURCE_KEY", "SOURCE_RECORD", "RECORD_COUNT", "SOURCE_RECORD", "CUSTOMER_NAME", "CUSTOMER", "SOURCE_SYSTEM", "SOURCE_RECORD" });
            SetExpectedCardinality(levels[9], "ORGANIZATION", "DEFINES", "1", "M");
            SetExpectedCardinality(levels[9], "CUSTOMER", "DEFINES", "M", "1");
            SetExpectedCardinality(levels[9], "PRODUCT", "DEFINES", "N", "M");
            SetExpectedCardinality(levels[9], "CUSTOMER", "OWNS", "M", "1");
            SetExpectedCardinality(levels[9], "ACCOUNT", "OWNS", "1", "M");
            SetExpectedCardinality(levels[9], "SOURCE_RECORD", "TRACES", "M", "1");
            SetExpectedCardinality(levels[9], "PRODUCT", "TRACES", "N", "M");
            SetExpectedCardinality(levels[9], "LOCATION", "TRACES", "M", "N");
            PopulateNameBank(levels[10],
                new string[] { "TENANT", "CUSTOMER", "PRODUCT", "ORDER", "EVENT", "DATA_SOURCE", "POLICY" },
                new string[] { "ORDER_LINE" }, new string[] { "OWNS", "PLACES", "RECORDS" },
                new string[] { "IDENTIFIES" },
                new string[] { "TENANT_ID", "CUSTOMER_ID", "PRODUCT_CODE", "ORDER_DATE", "SOURCE_NAME", "POLICY_CODE", "ORDER_STATUS" },
                new string[] { "ORDER_TOTAL", "ORDER_COUNT" }, new string[] { "TAGS" },
                new string[] { "TENANT", "OWNS", "CUSTOMER", "OWNS", "PRODUCT", "OWNS", "CUSTOMER", "PLACES", "ORDER", "PLACES", "PRODUCT", "PLACES", "ORDER", "RECORDS", "EVENT", "RECORDS", "DATA_SOURCE", "RECORDS", "POLICY", "RECORDS", "ORDER", "IDENTIFIES", "ORDER_LINE", "IDENTIFIES", "TENANT_ID", "TENANT", "CUSTOMER_ID", "CUSTOMER", "PRODUCT_CODE", "PRODUCT", "ORDER_DATE", "ORDER", "SOURCE_NAME", "DATA_SOURCE", "POLICY_CODE", "POLICY", "ORDER_TOTAL", "ORDER_LINE", "TAGS", "PRODUCT", "ORDER_COUNT", "CUSTOMER", "ORDER_STATUS", "ORDER" });
            SetExpectedCardinality(levels[10], "TENANT", "OWNS", "1", "M");
            SetExpectedCardinality(levels[10], "CUSTOMER", "OWNS", "M", "1");
            SetExpectedCardinality(levels[10], "PRODUCT", "OWNS", "N", "M");
            SetExpectedCardinality(levels[10], "CUSTOMER", "PLACES", "M", "1");
            SetExpectedCardinality(levels[10], "ORDER", "PLACES", "N", "M");
            SetExpectedCardinality(levels[10], "PRODUCT", "PLACES", "M", "N");
            SetExpectedCardinality(levels[10], "ORDER", "RECORDS", "M", "1");
            SetExpectedCardinality(levels[10], "EVENT", "RECORDS", "N", "M");
            SetExpectedCardinality(levels[10], "DATA_SOURCE", "RECORDS", "M", "N");
            SetExpectedCardinality(levels[10], "POLICY", "RECORDS", "1", "N");
            SetExpectedCardinality(levels[10], "ORDER", "IDENTIFIES", "M", "1");
            SetExpectedCardinality(levels[10], "ORDER_LINE", "IDENTIFIES", "1", "M");
            return levels;
        }

        // Sets the expected endpoint values for a required entity-relationship link.
        private static void SetExpectedCardinality(
            BlueprintLevel level,
            string firstWord,
            string secondWord,
            string firstCardinality,
            string secondCardinality)
        {
            if (!IsSupportedCardinality(firstCardinality) || !IsSupportedCardinality(secondCardinality))
            {
                throw new System.ArgumentException("Expected cardinalities must be 1, M, or N.");
            }

            RequiredConnection match = null;
            for (int i = 0; i < level.RequiredConnections.Count; i++)
            {
                RequiredConnection candidate = level.RequiredConnections[i];
                if (string.Equals(candidate.FirstWord, firstWord, System.StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(candidate.SecondWord, secondWord, System.StringComparison.OrdinalIgnoreCase))
                {
                    match = candidate;
                    break;
                }
            }

            if (match == null)
            {
                throw new System.InvalidOperationException(
                    string.Format("Cardinality requirement {0} - {1} is not a required connection.", firstWord, secondWord));
            }

            match.ExpectedFirstCardinality = firstCardinality;
            match.ExpectedSecondCardinality = secondCardinality;
        }

        private static bool IsSupportedCardinality(string cardinality)
        {
            return cardinality == "1" || cardinality == "M" || cardinality == "N";
        }

        // Adds categorized label words and the exact symbol pairs required to complete a level.
        private static void PopulateNameBank(
            BlueprintLevel level,
            string[] entities,
            string[] weakEntities,
            string[] relationships,
            string[] identifyingRelationships,
            string[] attributes,
            string[] derivedAttributes,
            string[] multivaluedAttributes,
            string[] connectionWords)
        {
            AddWords(level, ShapeKind.Rectangle, entities);
            AddWords(level, ShapeKind.WeakEntity, weakEntities);
            AddWords(level, ShapeKind.Diamond, relationships);
            AddWords(level, ShapeKind.IdentifyingRelationship, identifyingRelationships);
            AddWords(level, ShapeKind.Oval, attributes);
            AddWords(level, ShapeKind.DerivedAttribute, derivedAttributes);
            AddWords(level, ShapeKind.MultiValuedAttribute, multivaluedAttributes);

            for (int i = 0; i < connectionWords.Length; i += 2)
            {
                level.RequiredConnections.Add(new RequiredConnection
                {
                    FirstWord = connectionWords[i],
                    SecondWord = connectionWords[i + 1]
                });
            }
        }

        // Adds the supplied words to the pool for one symbol kind.
        private static void AddWords(BlueprintLevel level, ShapeKind kind, string[] words)
        {
            for (int i = 0; i < words.Length; i++)
            {
                level.NameWords.Add(new NameWord { Kind = kind, Text = words[i] });
            }
        }

        private static BlueprintLevel CreateLevel(
            int index,
            string code,
            string title,
            string stage,
            string scenario,
            string learningFocus,
            string milestone,
            int parMoves,
            int entities,
            int weakEntities,
            int relationships,
            int identifyingRelationships,
            int attributes,
            int derivedAttributes,
            int multivaluedAttributes)
        {
            BlueprintLevel level = new BlueprintLevel
            {
                Index = index,
                Code = code,
                Title = title,
                Stage = stage,
                Scenario = scenario,
                LearningFocus = learningFocus,
                Milestone = milestone,
                ParMoves = parMoves
            };
            SetShapeRequirements(
                level, entities, weakEntities, relationships, identifyingRelationships,
                attributes, derivedAttributes, multivaluedAttributes);
            return level;
        }

        // Assigns the required shape counts for each category in a level.
        private static void SetShapeRequirements(
            BlueprintLevel level,
            int entities,
            int weakEntities,
            int relationships,
            int identifyingRelationships,
            int attributes,
            int derivedAttributes,
            int multivaluedAttributes)
        {
            SetShapeRequirement(level, ShapeKind.Rectangle, entities);
            SetShapeRequirement(level, ShapeKind.WeakEntity, weakEntities);
            SetShapeRequirement(level, ShapeKind.Diamond, relationships);
            SetShapeRequirement(level, ShapeKind.IdentifyingRelationship, identifyingRelationships);
            SetShapeRequirement(level, ShapeKind.Oval, attributes);
            SetShapeRequirement(level, ShapeKind.DerivedAttribute, derivedAttributes);
            SetShapeRequirement(level, ShapeKind.MultiValuedAttribute, multivaluedAttributes);
        }

        // Keeps a level's placement budget equal to its required count for one shape kind.
        private static void SetShapeRequirement(BlueprintLevel level, ShapeKind kind, int count)
        {
            level.RequiredShapeCounts[kind] = count;
            level.ShapeBudgets[kind] = count;
        }
    }
}
