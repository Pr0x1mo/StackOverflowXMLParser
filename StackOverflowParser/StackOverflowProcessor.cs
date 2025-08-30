using System.Data.Odbc;
using System.Text.RegularExpressions;
using System.Xml;
using System.IO;
using System.Xml;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Data.Odbc;
using System.Security.Cryptography;



namespace StackOverflowParser
{
    public class StackOverflowProcessor
    {
        // Your CAINE normalize method - creates error signatures
        private static string Normalize(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var t = s.ToLowerInvariant();

            // Remove common SQL error prefixes
            t = Regex.Replace(t, @"^(error\s*:?\s*|msg\s*\d+.*?:\s*)", "", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"\s*\(.*?\)\s*$", ""); // Remove trailing parentheses
            t = Regex.Replace(t, @"\s+", " ").Trim(); // Clean whitespace

            return t;
        }

        // CREATE ALL ENHANCED CAINE TABLES
        public void CreateEnhancedCAINETables()
        {
            Console.WriteLine("=== CREATING ENHANCED CAINE TABLES ===");

            try
            {
                using (var conn = OpenCAINEConnection())
                {
                    // 1. Experts table for quality scoring
                    var createExpertsTable = @"
                        CREATE TABLE IF NOT EXISTS default.cai_experts (
                            user_id STRING,
                            site_name STRING,
                            display_name STRING,
                            reputation INT,
                            up_votes INT,
                            down_votes INT,
                            expertise_score DOUBLE,
                            created_at TIMESTAMP
                        )";

                    // 2. Tags table for categorization
                    var createTagsTable = @"
                        CREATE TABLE IF NOT EXISTS default.cai_tags (
                            tag_name STRING,
                            site_name STRING,
                            usage_count INT,
                            category STRING,
                            excerpt_post_id STRING,
                            wiki_post_id STRING,
                            created_at TIMESTAMP
                        )";

                    // 3. Post relationships table
                    var createRelationshipsTable = @"
                        CREATE TABLE IF NOT EXISTS default.cai_post_relationships (
                            post_id STRING,
                            related_post_id STRING,
                            site_name STRING,
                            relationship_type STRING,
                            created_at TIMESTAMP
                        )";

                    // 4. Enhanced comments table
                    var createCommentsTable = @"
                        CREATE TABLE IF NOT EXISTS default.cai_post_comments (
                            comment_id STRING,
                            post_id STRING,
                            site_name STRING,
                            text STRING,
                            score INT,
                            user_id STRING,
                            created_at TIMESTAMP
                        )";

                    using (var cmd = new OdbcCommand(createExpertsTable, conn)) cmd.ExecuteNonQuery();
                    using (var cmd = new OdbcCommand(createTagsTable, conn)) cmd.ExecuteNonQuery();
                    using (var cmd = new OdbcCommand(createRelationshipsTable, conn)) cmd.ExecuteNonQuery();
                    using (var cmd = new OdbcCommand(createCommentsTable, conn)) cmd.ExecuteNonQuery();

                    Console.WriteLine("All enhanced tables created successfully!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Table creation failed: {ex.Message}");
            }
        }

        // MAIN COMPREHENSIVE PROCESSOR
        public void ProcessAllStackExchangeData(string baseDirectory)
        {
            Console.WriteLine("=== COMPREHENSIVE STACK EXCHANGE PROCESSING ===");
            Console.WriteLine($"Base directory: {baseDirectory}");
            Console.WriteLine("Processing all sites and file types for CAINE enhancement...\n");

            // Step 1: Create enhanced tables first
            CreateEnhancedCAINETables();

            // Step 2: Process each site based on your actual folder structure
            var siteFolders = new[]
            {
                "datascience.stackexchange.com",
                "dba.meta.stackexchange.com",
                "dba.stackexchange.com"
            };

            foreach (var folder in siteFolders)
            {
                var sitePath = Path.Combine(baseDirectory, folder);
                var exists = Directory.Exists(sitePath);
                Console.WriteLine($"  {folder}: {(exists ? "FOUND" : "NOT FOUND")} at {sitePath}");

                if (exists)
                {
                    var files = Directory.GetFiles(sitePath);
                    Console.WriteLine($"    Files: {string.Join(", ", files.Select(Path.GetFileName))}");
                    Console.WriteLine($"\n=== PROCESSING {folder.ToUpper()} ===");
                    ProcessSite(sitePath, folder);
                }
            }

            Console.WriteLine("\n=== ALL PROCESSING COMPLETE ===");
            Console.WriteLine("CAINE has been comprehensively enhanced!");
        }

        private void ProcessSite(string sitePath, string siteName)
        {
            // Process ONLY supporting data files - NO Posts processing

            // 1. Users (for expert identification) - Skip if already processed
            if (!HasExpertsForSite(siteName))
            {
                ProcessUsersFile(sitePath, siteName);
            }
            else
            {
                Console.WriteLine($"  [SKIP] Users already processed for {siteName}");
            }

            // 2. Tags (for categorization)  
            ProcessTagsFile(sitePath, siteName);

            // 3. REMOVED Posts processing - you already have your core knowledge base

            // 4. PostLinks (relationships between errors)
            ProcessPostLinksFile(sitePath, siteName);

            // 5. Comments (community insights)
            ProcessCommentsFile(sitePath, siteName);
        }

        // Check if experts already exist for a site
        private bool HasExpertsForSite(string siteName)
        {
            try
            {
                using (var conn = OpenCAINEConnection())
                using (var cmd = new OdbcCommand($"SELECT COUNT(*) FROM default.cai_experts WHERE site_name = '{siteName}'", conn))
                {
                    return (long)cmd.ExecuteScalar() > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        // USERS FILE PROCESSOR
        private void ProcessUsersFile(string sitePath, string siteName)
        {
            var usersFile = Path.Combine(sitePath, "Users.xml");
            if (!File.Exists(usersFile))
            {
                Console.WriteLine($"  [SKIP] Users.xml file not found in {siteName}");
                return;
            }

            int totalUsers = 0;
            int expertsAdded = 0;

            Console.WriteLine($"  Processing Users from {siteName}...");

            var settings = new XmlReaderSettings { IgnoreWhitespace = true, ValidationType = ValidationType.None };

            try
            {
                using (var fileStream = new FileStream(usersFile, FileMode.Open, FileAccess.Read))
                using (var reader = XmlReader.Create(fileStream, settings))
                using (var conn = OpenCAINEConnection())
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element && reader.Name == "row")
                        {
                            totalUsers++;

                            var userId = reader.GetAttribute("Id") ?? "";
                            var reputation = int.Parse(reader.GetAttribute("Reputation") ?? "0");
                            var upVotes = int.Parse(reader.GetAttribute("UpVotes") ?? "0");
                            var downVotes = int.Parse(reader.GetAttribute("DownVotes") ?? "0");
                            var displayName = reader.GetAttribute("DisplayName") ?? "Unknown";

                            // Store experts based on site-specific thresholds
                            var repThreshold = siteName.Contains("stackoverflow") ? 10000 :
                                             siteName.Contains("dba") ? 5000 : 2000;

                            if (reputation >= repThreshold && upVotes > downVotes * 3)
                            {
                                var expertiseScore = CalculateExpertiseScore(reputation, upVotes, downVotes);

                                var insertSql = $@"
                                    INSERT INTO default.cai_experts VALUES (
                                        '{userId}',
                                        '{siteName}',
                                        '{EscapeForSQL(displayName)}',
                                        {reputation},
                                        {upVotes},
                                        {downVotes},
                                        {expertiseScore},
                                        current_timestamp()
                                    )";

                                try
                                {
                                    using (var cmd = new OdbcCommand(insertSql, conn))
                                    {
                                        cmd.ExecuteNonQuery();
                                        expertsAdded++;
                                    }
                                }
                                catch { /* Skip duplicate experts */ }
                            }

                            if (totalUsers % 25000 == 0)
                            {
                                Console.WriteLine($"    [PROGRESS] {totalUsers:N0} users, {expertsAdded} experts");
                            }
                        }
                    }
                }

                Console.WriteLine($"  Users complete: {totalUsers:N0} processed, {expertsAdded} experts stored");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [ERROR] Users processing failed: {ex.Message}");
            }
        }

        // TAGS FILE PROCESSOR
        private void ProcessTagsFile(string sitePath, string siteName)
        {
            var tagsFile = Path.Combine(sitePath, "Tags.xml");
            if (!File.Exists(tagsFile))
            {
                Console.WriteLine($"  [SKIP] Tags.xml file not found in {siteName}");
                return;
            }

            int totalTags = 0;
            int relevantTags = 0;

            Console.WriteLine($"  Processing Tags from {siteName}...");

            var settings = new XmlReaderSettings { IgnoreWhitespace = true, ValidationType = ValidationType.None };

            try
            {
                using (var fileStream = new FileStream(tagsFile, FileMode.Open, FileAccess.Read))
                using (var reader = XmlReader.Create(fileStream, settings))
                using (var conn = OpenCAINEConnection())
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element && reader.Name == "row")
                        {
                            totalTags++;

                            var tagName = reader.GetAttribute("TagName") ?? "";
                            var count = int.Parse(reader.GetAttribute("Count") ?? "0");
                            var excerpt = reader.GetAttribute("ExcerptPostId") ?? "";
                            var wiki = reader.GetAttribute("WikiPostId") ?? "";

                            // Filter by relevance and usage
                            if (IsDatabaseRelevantTag(tagName, siteName) && count >= 10)
                            {
                                relevantTags++;
                                var category = CategorizeTag(tagName);

                                var insertSql = $@"
                                    INSERT INTO default.cai_tags VALUES (
                                        '{EscapeForSQL(tagName)}',
                                        '{siteName}',
                                        {count},
                                        '{EscapeForSQL(category)}',
                                        '{EscapeForSQL(excerpt)}',
                                        '{EscapeForSQL(wiki)}',
                                        current_timestamp()
                                    )";

                                try
                                {
                                    using (var cmd = new OdbcCommand(insertSql, conn))
                                    {
                                        cmd.ExecuteNonQuery();
                                    }
                                }
                                catch { /* Skip failed inserts */ }
                            }

                            if (totalTags % 5000 == 0)
                            {
                                Console.WriteLine($"    [PROGRESS] {totalTags:N0} tags, {relevantTags} relevant");
                            }
                        }
                    }
                }

                Console.WriteLine($"  Tags complete: {totalTags:N0} processed, {relevantTags} stored");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [ERROR] Tags processing failed: {ex.Message}");
            }
        }

        // POSTS FILE PROCESSOR
        public void ProcessPostsFile(string sitePath, string siteName)
        {
            var postsFile = Path.Combine(sitePath, "Posts.xml");
            if (!File.Exists(postsFile))
            {
                Console.WriteLine($"  [SKIP] Posts.xml file not found in {siteName}");
                return;
            }

            int totalProcessed = 0;
            int errorPostsFound = 0;
            int uploadedToCAINE = 0;

            var questions = new Dictionary<string, StackOverflowPost>();
            var answers = new List<StackOverflowAnswer>();

            Console.WriteLine($"  Processing Posts from {siteName}...");

            var settings = new XmlReaderSettings
            {
                IgnoreWhitespace = true,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                ValidationType = ValidationType.None
            };

            try
            {
                using (var fileStream = new FileStream(postsFile, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1024 * 1024))
                using (var reader = XmlReader.Create(fileStream, settings))
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element && reader.Name == "row")
                        {
                            var postType = reader.GetAttribute("PostTypeId");

                            if (postType == "1") // Questions
                            {
                                var tags = reader.GetAttribute("Tags") ?? "";
                                var title = reader.GetAttribute("Title") ?? "";
                                var body = reader.GetAttribute("Body") ?? "";

                                // Site-specific filtering
                                bool isRelevant = false;
                                if (siteName.Contains("dba"))
                                {
                                    isRelevant = IsDatabaseErrorRelated(title, body);
                                }
                                else if (siteName.Contains("datascience"))
                                {
                                    isRelevant = IsAnalyticsRelated(title, body, tags);
                                }

                                if (isRelevant)
                                {
                                    errorPostsFound++;

                                    var post = new StackOverflowPost
                                    {
                                        Id = reader.GetAttribute("Id") ?? "",
                                        Title = title,
                                        Body = body,
                                        Tags = tags,
                                        Score = int.Parse(reader.GetAttribute("Score") ?? "0"),
                                        ViewCount = int.Parse(reader.GetAttribute("ViewCount") ?? "0"),
                                        AnswerCount = int.Parse(reader.GetAttribute("AnswerCount") ?? "0"),
                                        CreationDate = reader.GetAttribute("CreationDate") ?? "",
                                        AcceptedAnswerId = reader.GetAttribute("AcceptedAnswerId"),
                                        OwnerUserId = reader.GetAttribute("OwnerUserId") ?? "",
                                        SiteName = siteName
                                    };

                                    post.ErrorSignature = Normalize(post.Title);

                                    // Site-specific quality thresholds
                                    var scoreThreshold = siteName.Contains("dba") ? 2 : 1;
                                    var answerThreshold = 1;

                                    if (post.Score >= scoreThreshold && post.AnswerCount >= answerThreshold)
                                    {
                                        questions[post.Id] = post;
                                    }
                                }
                            }
                            else if (postType == "2") // Answers
                            {
                                var parentId = reader.GetAttribute("ParentId") ?? "";
                                if (!string.IsNullOrEmpty(parentId) && questions.ContainsKey(parentId))
                                {
                                    var answer = new StackOverflowAnswer
                                    {
                                        Id = reader.GetAttribute("Id") ?? "",
                                        ParentId = parentId,
                                        Body = reader.GetAttribute("Body") ?? "",
                                        Score = int.Parse(reader.GetAttribute("Score") ?? "0"),
                                        CreationDate = reader.GetAttribute("CreationDate") ?? "",
                                        IsAccepted = reader.GetAttribute("Id") == questions[parentId].AcceptedAnswerId,
                                        OwnerUserId = reader.GetAttribute("OwnerUserId") ?? ""
                                    };

                                    answers.Add(answer);
                                }
                            }

                            totalProcessed++;

                            if (totalProcessed % 50000 == 0)
                            {
                                Console.WriteLine($"    [PROGRESS] {totalProcessed:N0} posts, {errorPostsFound} relevant, {questions.Count} quality Q&As");
                            }
                        }
                    }
                }

                // Upload to CAINE
                Console.WriteLine($"  Uploading {questions.Count} Q&A pairs to CAINE...");
                uploadedToCAINE = UploadQuestionsToCAINE(questions, answers, siteName);

                Console.WriteLine($"  Posts complete: {errorPostsFound} relevant posts, {uploadedToCAINE} uploaded to CAINE");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [ERROR] Posts processing failed: {ex.Message}");
            }
        }

        // POST LINKS PROCESSOR
        private void ProcessPostLinksFile(string sitePath, string siteName)
        {
            var linksFile = Path.Combine(sitePath, "PostLinks.xml");
            if (!File.Exists(linksFile))
            {
                Console.WriteLine($"  [SKIP] PostLinks.xml file not found in {siteName}");
                return;
            }

            int totalLinks = 0;
            int relationshipsStored = 0;

            Console.WriteLine($"  Processing PostLinks from {siteName}...");

            var settings = new XmlReaderSettings { IgnoreWhitespace = true, ValidationType = ValidationType.None };

            try
            {
                using (var fileStream = new FileStream(linksFile, FileMode.Open, FileAccess.Read))
                using (var reader = XmlReader.Create(fileStream, settings))
                using (var conn = OpenCAINEConnection())
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element && reader.Name == "row")
                        {
                            totalLinks++;

                            var postId = reader.GetAttribute("PostId") ?? "";
                            var relatedPostId = reader.GetAttribute("RelatedPostId") ?? "";
                            var linkType = reader.GetAttribute("LinkTypeId") ?? "";

                            // Store useful relationships (1=duplicate, 3=related)
                            if (linkType == "1" || linkType == "3")
                            {
                                var relationshipType = linkType == "1" ? "DUPLICATE" : "RELATED";

                                var insertSql = $@"
                                    INSERT INTO default.cai_post_relationships VALUES (
                                        '{postId}',
                                        '{relatedPostId}',
                                        '{siteName}',
                                        '{relationshipType}',
                                        current_timestamp()
                                    )";

                                try
                                {
                                    using (var cmd = new OdbcCommand(insertSql, conn))
                                    {
                                        cmd.ExecuteNonQuery();
                                        relationshipsStored++;
                                    }
                                }
                                catch { /* Skip failed inserts */ }
                            }

                            if (totalLinks % 50000 == 0)
                            {
                                Console.WriteLine($"    [PROGRESS] {totalLinks:N0} links, {relationshipsStored} relationships");
                            }
                        }
                    }
                }

                Console.WriteLine($"  PostLinks complete: {totalLinks:N0} processed, {relationshipsStored} relationships stored");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [ERROR] PostLinks processing failed: {ex.Message}");
            }
        }

        // COMMENTS PROCESSOR
        private void ProcessCommentsFile(string sitePath, string siteName)
        {
            var commentsFile = Path.Combine(sitePath, "Comments.xml");
            if (!File.Exists(commentsFile))
            {
                Console.WriteLine($"  [SKIP] Comments.xml file not found in {siteName}");
                return;
            }

            int totalComments = 0;
            int usefulCommentsStored = 0;

            Console.WriteLine($"  Processing Comments from {siteName}...");

            var settings = new XmlReaderSettings { IgnoreWhitespace = true, ValidationType = ValidationType.None };

            try
            {
                using (var fileStream = new FileStream(commentsFile, FileMode.Open, FileAccess.Read))
                using (var reader = XmlReader.Create(fileStream, settings))
                using (var conn = OpenCAINEConnection())
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element && reader.Name == "row")
                        {
                            totalComments++;

                            var commentId = reader.GetAttribute("Id") ?? "";
                            var postId = reader.GetAttribute("PostId") ?? "";
                            var text = reader.GetAttribute("Text") ?? "";
                            var score = int.Parse(reader.GetAttribute("Score") ?? "0");
                            var userId = reader.GetAttribute("UserId") ?? "";

                            // Only store high-value comments
                            if (score >= 2 && IsUsefulComment(text))
                            {
                                var insertSql = $@"
                                    INSERT INTO default.cai_post_comments VALUES (
                                        '{commentId}',
                                        '{postId}',
                                        '{siteName}',
                                        '{EscapeForSQL(text)}',
                                        {score},
                                        '{userId}',
                                        current_timestamp()
                                    )";

                                try
                                {
                                    using (var cmd = new OdbcCommand(insertSql, conn))
                                    {
                                        cmd.ExecuteNonQuery();
                                        usefulCommentsStored++;
                                    }
                                }
                                catch { /* Skip failed inserts */ }
                            }

                            if (totalComments % 100000 == 0)
                            {
                                Console.WriteLine($"    [PROGRESS] {totalComments:N0} comments, {usefulCommentsStored} useful");
                            }
                        }
                    }
                }

                Console.WriteLine($"  Comments complete: {totalComments:N0} processed, {usefulCommentsStored} stored");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [ERROR] Comments processing failed: {ex.Message}");
            }
        }

        // UPLOAD ENHANCED Q&A TO CAINE
        private int UploadQuestionsToCAINE(Dictionary<string, StackOverflowPost> questions,
                                         List<StackOverflowAnswer> answers, string siteName)
        {
            int uploaded = 0;

            using (var conn = OpenCAINEConnection())
            {
                foreach (var question in questions.Values)
                {
                    try
                    {
                        var questionAnswers = answers.Where(a => a.ParentId == question.Id)
                                                    .OrderByDescending(a => a.IsAccepted)
                                                    .ThenByDescending(a => a.Score)
                                                    .Take(3)
                                                    .ToList();

                        if (questionAnswers.Count == 0) continue;

                        var errorText = $"{question.Title}\n\n{CleanHtml(question.Body)}";

                        // Limit text length to prevent SQL issues
                        if (errorText.Length > 8000)
                        {
                            errorText = errorText.Substring(0, 8000) + "... [TRUNCATED]";
                        }

                        var signature = Normalize(question.Title);
                        var hash = Sha256Hex(signature);

                        // Check for duplicates
                        using (var checkCmd = new OdbcCommand($@"
                            SELECT COUNT(*) FROM default.cai_error_kb WHERE error_hash = '{hash}'
                        ", conn))
                        {
                            var existingCount = (long)checkCmd.ExecuteScalar();
                            if (existingCount > 0) continue;
                        }

                        var steps = questionAnswers.Select(a => {
                            var cleaned = CleanHtml(a.Body);
                            // Limit each step to prevent SQL parsing issues
                            return cleaned.Length > 1500 ? cleaned.Substring(0, 1500) + "... [TRUNCATED]" : cleaned;
                        }).Where(s => !string.IsNullOrEmpty(s)).ToList();

                        if (steps.Count == 0) continue;

                        var stepsArray = "array(" + string.Join(",", steps.Select(s => $"'{EscapeForSQL(s)}'")) + ")";

                        // Enhanced insert with site context
                        var baseUrl = GetSiteBaseUrl(siteName);
                        var insertSql = $@"
                            INSERT INTO default.cai_error_kb VALUES (
                                '{Guid.NewGuid()}',
                                current_timestamp(),
                                '{siteName}',
                                NULL, NULL, NULL,
                                '{EscapeForSQL(errorText)}',
                                '{EscapeForSQL(signature)}',
                                '{hash}',
                                NULL,
                                array(),
                                NULL,
                                {stepsArray},
                                NULL,
                                array('{baseUrl}/q/{question.Id}'),
                                NULL, NULL,
                                'Imported from {siteName}',
                                NULL
                            )";

                        using (var insertCmd = new OdbcCommand(insertSql, conn))
                        {
                            insertCmd.ExecuteNonQuery();
                            uploaded++;
                        }

                        if (uploaded % 10 == 0)
                        {
                            Console.WriteLine($"    [UPLOAD] {uploaded} errors uploaded...");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    [WARNING] Failed to upload question {question.Id}: {ex.Message}");
                    }
                }
            }

            return uploaded;
        }

        // YOUR ENHANCED SEARCH METHOD FOR CAINE
        public string GetEnhancedSearchQuery(string userSearchTerm)
        {
            var escaped = userSearchTerm.Replace("'", "''");

            return $@"
                SELECT 
                    kb.error_signature,
                    kb.resolution_steps,
                    kb.error_text,
                    kb.references,
                    kb.source,
                    
                    -- Quality scoring
                    COALESCE(fb.success_rate, 0.5) as user_feedback_score,
                    COALESCE(expert.expertise_score, 1.0) as expert_score,
                    COALESCE(expert.display_name, 'Community') as solution_author,
                    
                    -- Context
                    COALESCE(tags.category, 'General') as error_category,
                    
                    -- Final composite score for ranking
                    (COALESCE(fb.success_rate, 0.5) * 
                     COALESCE(expert.expertise_score, 1.0) * 
                     CASE WHEN tags.category IS NOT NULL THEN 1.1 ELSE 1.0 END) as final_quality_score

                FROM default.cai_error_kb kb

                LEFT JOIN (
                    SELECT solution_hash, 
                           AVG(CASE WHEN was_helpful THEN 1.0 ELSE 0.0 END) as success_rate
                    FROM default.cai_feedback
                    GROUP BY solution_hash
                    HAVING COUNT(*) >= 2
                ) fb ON kb.error_hash = fb.solution_hash

                LEFT JOIN default.cai_experts expert 
                    ON REGEXP_EXTRACT(kb.references[1], '/q/([0-9]+)', 1) = expert.user_id
                    AND kb.source = expert.site_name

                LEFT JOIN default.cai_tags tags 
                    ON (kb.error_text LIKE CONCAT('%', tags.tag_name, '%')
                        OR kb.error_signature LIKE CONCAT('%', tags.tag_name, '%'))
                    AND kb.source = tags.site_name

                WHERE 
                    (lower(kb.error_signature) LIKE '%{escaped}%'
                     OR lower(kb.error_text) LIKE '%{escaped}%')

                ORDER BY 
                    final_quality_score DESC,
                    kb.created_at DESC

                LIMIT 10";
        }

        // HELPER METHODS
        public OdbcConnection OpenCAINEConnection()
        {
            var conn = new OdbcConnection("DSN=CAINE_Databricks;");
            conn.Open();
            return conn;
        }

        private static string EscapeForSQL(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";

            return input.Replace("\\", "\\\\")
                        .Replace("'", "''")
                        .Replace("\"", "\\\"")
                        .Replace("\r", "")
                        .Replace("\n", "\\n")
                        .Replace("\t", "\\t")
                        .Replace("[", "(")
                        .Replace("]", ")")
                        .Replace("{", "(")
                        .Replace("}", ")")
                        .Replace("`", "'")
                        .Replace("$", "\\$")
                        .Replace("@", "\\@")
                        .Replace("#", "\\#")
                        .Replace("%", "\\%")
                        .Replace("&", "and")
                        .Replace("|", "or")
                        .Replace("^", "")
                        .Replace("~", "")
                        .Replace("*", "")
                        .Replace("+", "plus")
                        .Replace("=", "equals")
                        .Replace("<", "less than")
                        .Replace(">", "greater than");
        }

        private static string Sha256Hex(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";

            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
                var sb = new System.Text.StringBuilder(bytes.Length * 2);
                foreach (var b in bytes)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        private string CleanHtml(string? html)
        {
            if (string.IsNullOrEmpty(html)) return "";

            var cleaned = Regex.Replace(html, @"<code[^>]*>(.*?)</code>", " (CODE: $1) ", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            cleaned = Regex.Replace(cleaned, @"<pre[^>]*>(.*?)</pre>", " (CODE BLOCK: $1) ", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            cleaned = Regex.Replace(cleaned, @"<[^>]+>", " ", RegexOptions.IgnoreCase);
            cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();

            return cleaned;
        }

        private bool IsSqlServerRelated(string? tags)
        {
            if (string.IsNullOrEmpty(tags)) return false;

            var excludeTags = new[] { "mysql", "postgresql", "oracle", "sqlite", "mongodb" };
            foreach (var exclude in excludeTags)
            {
                if (tags.Contains(exclude)) return false;
            }

            var sqlServerTags = new[]
            {
                "sql-server", "tsql", "ssms", "t-sql", "mssql", "microsoft-sql-server",
                "sql-server-2019", "sql-server-2017", "sql-server-2016", "sql-server-2014",
                "sql-server-2012", "sql-server-2008", "sql-server-2005", "msdtc"
            };

            foreach (var tag in sqlServerTags)
            {
                if (tags.Contains(tag)) return true;
            }

            return false;
        }

        private bool IsErrorRelated(string? title, string? body)
        {
            if (string.IsNullOrEmpty(title)) return false;

            var titleLower = title.ToLowerInvariant();
            var bodyLower = body?.ToLowerInvariant() ?? "";

            // Exclude generic questions
            string[] excludeStrings = {
                "how do i", "how can i", "how to", "what is", "what are", "what's the",
                "which is", "best way", "best practice", "difference between",
                "tutorial", "example", "guide", "learning", "beginner"
            };

            foreach (string exclude in excludeStrings)
            {
                if (titleLower.Contains(exclude)) return false;
            }

            // Must contain error indicators
            string[] requiredErrorPatterns = {
                "msg ", "level ", "state ", "error ", "exception", "failed", "timeout",
                "invalid object", "invalid column", "conversion failed", "login failed",
                "deadlock", "corrupt", "crash", "sqlexception", "system.data.sqlclient",
                "connection timeout", "access denied", "permission denied", "syntax error"
            };

            string fullText = titleLower + " " + bodyLower;

            foreach (string pattern in requiredErrorPatterns)
            {
                if (fullText.Contains(pattern)) return true;
            }

            return false;
        }

        private bool IsDatabaseErrorRelated(string? title, string? body)
        {
            if (string.IsNullOrEmpty(title)) return false;

            var text = $"{title ?? ""} {body ?? ""}".ToLowerInvariant();
            var errorKeywords = new[]
            {
                "error", "problem", "issue", "fail", "exception", "timeout",
                "corrupt", "crash", "deadlock", "blocking", "slow", "performance"
            };

            return errorKeywords.Any(keyword => text.Contains(keyword));
        }

        private bool IsAnalyticsRelated(string? title, string? body, string? tags)
        {
            var text = $"{title ?? ""} {body ?? ""} {tags ?? ""}".ToLowerInvariant();
            var analyticsKeywords = new[]
            {
                "performance", "optimization", "query", "index", "statistics",
                "execution plan", "sql", "database", "analytics", "machine learning",
                "data analysis", "algorithm", "regression", "classification"
            };

            return analyticsKeywords.Any(keyword => text.Contains(keyword));
        }

        private bool IsDatabaseRelevantTag(string? tagName, string siteName)
        {
            if (string.IsNullOrEmpty(tagName)) return false;

            // All tags relevant for DBA and DataScience sites
            if (siteName.Contains("dba") || siteName.Contains("datascience")) return true;

            // For stackoverflow, filter to database tags only
            var dbTags = new[]
            {
                "sql", "database", "mysql", "postgresql", "oracle", "sql-server", "sqlite",
                "mongodb", "nosql", "performance", "query", "index", "backup", "replication",
                "tsql", "stored-procedures", "triggers", "views"
            };

            return dbTags.Any(tag => tagName.ToLowerInvariant().Contains(tag));
        }

        private string CategorizeTag(string? tagName)
        {
            if (string.IsNullOrEmpty(tagName)) return "General";

            var lower = tagName.ToLowerInvariant();

            if (lower.Contains("performance") || lower.Contains("optimization") || lower.Contains("slow")) return "Performance";
            if (lower.Contains("security") || lower.Contains("permission") || lower.Contains("authentication")) return "Security";
            if (lower.Contains("backup") || lower.Contains("restore") || lower.Contains("recovery")) return "Backup/Recovery";
            if (lower.Contains("index") || lower.Contains("query") || lower.Contains("plan")) return "Query/Index";
            if (lower.Contains("replication") || lower.Contains("cluster") || lower.Contains("availability")) return "High Availability";
            if (lower.Contains("version") || lower.Contains("2019") || lower.Contains("2017") || lower.Contains("2016")) return "Version-Specific";
            if (lower.Contains("connect") || lower.Contains("timeout") || lower.Contains("network")) return "Connectivity";
            if (lower.Contains("transaction") || lower.Contains("deadlock") || lower.Contains("lock")) return "Concurrency";

            return "General";
        }

        private double CalculateExpertiseScore(int reputation, int upVotes, int downVotes)
        {
            var voteRatio = downVotes > 0 ? (double)upVotes / downVotes : upVotes;
            var reputationScore = Math.Log10(reputation + 1);
            return Math.Min(reputationScore * Math.Min(voteRatio / 10, 5), 10.0);
        }

        private bool IsUsefulComment(string? text)
        {
            if (string.IsNullOrEmpty(text) || text.Length < 15) return false;

            var useful = new[]
            {
                "worked", "alternative", "try", "important", "warning", "note",
                "careful", "security", "performance", "better", "updated",
                "version", "deprecated", "recommend", "avoid", "solution"
            };

            var textLower = text.ToLowerInvariant();
            return useful.Any(keyword => textLower.Contains(keyword));
        }

        private string GetSiteBaseUrl(string siteName)
        {
            if (siteName.Contains("stackoverflow")) return "https://stackoverflow.com";
            if (siteName.Contains("dba")) return "https://dba.stackexchange.com";
            if (siteName.Contains("datascience")) return "https://datascience.stackexchange.com";
            return "https://stackexchange.com";
        }
    }

    // ENHANCED DATA CLASSES
    public class StackOverflowPost
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
        public string Tags { get; set; } = "";
        public int Score { get; set; }
        public int ViewCount { get; set; }
        public int AnswerCount { get; set; }
        public string CreationDate { get; set; } = "";
        public string? AcceptedAnswerId { get; set; }
        public string ErrorSignature { get; set; } = "";
        public string OwnerUserId { get; set; } = "";
        public string SiteName { get; set; } = "";
    }

    public class StackOverflowAnswer
    {
        public string Id { get; set; } = "";
        public string ParentId { get; set; } = "";
        public string Body { get; set; } = "";
        public int Score { get; set; }
        public string CreationDate { get; set; } = "";
        public bool IsAccepted { get; set; }
        public string OwnerUserId { get; set; } = "";
    }
}