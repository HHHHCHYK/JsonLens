using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using JsonLens.Models;

namespace JsonLens.Services
{
    public class CommentService
    {
        private readonly string _metaDirectory;
        private readonly ILocalizationService _localizationService;

        public CommentService(ILocalizationService localizationService)
        {
            _localizationService = localizationService;
            _metaDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "meta");
            if (!Directory.Exists(_metaDirectory))
            {
                Directory.CreateDirectory(_metaDirectory);
            }
        }

        public async Task SaveCommentMetaAsync(string originalFilePath, JsonNodeModel rootNode)
        {
            var comments = new List<CommentAnchor>();
            FindComments(rootNode, string.Empty, new List<string>(), comments);

            if (comments.Count == 0) return;

            var meta = new CommentMetaFile
            {
                OriginalFilePath = originalFilePath,
                Comments = comments
            };

            var fileName = $"{Path.GetFileNameWithoutExtension(originalFilePath)}_{DateTime.Now:yyyyMMddHHmmss}.json";
            var metaPath = Path.Combine(_metaDirectory, fileName);

            var json = JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(metaPath, json);
        }

        public async Task<List<CommentAnchor>?> LoadLatestCommentMetaAsync(string originalFilePath)
        {
            var baseName = Path.GetFileNameWithoutExtension(originalFilePath);
            var files = Directory.GetFiles(_metaDirectory, $"{baseName}_*.json")
                                 .OrderByDescending(f => f)
                                 .ToList();

            foreach (var file in files)
            {
                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var meta = JsonSerializer.Deserialize<CommentMetaFile>(json);
                    
                    if (meta != null && string.Equals(meta.OriginalFilePath, originalFilePath, StringComparison.OrdinalIgnoreCase))
                    {
                        return meta.Comments;
                    }
                }
                catch
                {
                    // Ignore parse errors, try next
                }
            }

            return null;
        }

        private void FindComments(JsonNodeModel node, string currentPath, List<string> ancestorChain, List<CommentAnchor> anchors)
        {
            if (node.IsComment && !IsInsideOrphanContainer(node))
            {
                var parent = node.Parent;
                var anchor = new CommentAnchor
                {
                    Id = node.Id,
                    CommentText = node.Value,
                    PrimaryPath = currentPath,
                    ParentKeyName = parent?.Key ?? string.Empty,
                    AncestorChain = new List<string>(ancestorChain),
                    SiblingsHash = GenerateSiblingsHash(parent),
                    SelfSignature = GenerateNodeSignature(parent),
                    PrevSiblingSignature = GetRelativeSiblingSignature(parent, parent?.Children.IndexOf(node) ?? -1, -1),
                    NextSiblingSignature = GetRelativeSiblingSignature(parent, parent?.Children.IndexOf(node) ?? -1, 1)
                };
                anchors.Add(anchor);
            }

            var nextPath = string.IsNullOrEmpty(currentPath) ? node.Key : $"{currentPath}/{node.Key}";
            var nextChain = new List<string>(ancestorChain) { node.Key };

            if (node.Type == JsonNodeType.Array)
            {
                for (int i = 0; i < node.Children.Count; i++)
                {
                    var child = node.Children[i];
                    var childPath = $"{nextPath}[{i}]";
                    FindComments(child, childPath, nextChain, anchors);
                }
            }
            else
            {
                foreach (var child in node.Children)
                {
                    FindComments(child, nextPath, nextChain, anchors);
                }
            }
        }
        
        private bool IsInsideOrphanContainer(JsonNodeModel node)
        {
            var current = node;
            while (current != null)
            {
                if (current.IsOrphanContainer) return true;
                current = current.Parent;
            }
            return false;
        }

        private string GenerateSiblingsHash(JsonNodeModel? parent)
        {
            if (parent == null) return string.Empty;
            var sb = new StringBuilder();
            foreach (var child in parent.Children)
            {
                if (child.IsComment || child.IsOrphanContainer) continue;
                sb.Append($"{child.Key}:{child.Type};");
            }
            return sb.ToString();
        }

        private string GenerateNodeSignature(JsonNodeModel? node)
        {
            if (node == null) return "null";
            if (node.Type == JsonNodeType.Object) 
            {
                var keys = string.Join(",", node.Children.Where(c => !c.IsComment && !c.IsOrphanContainer).Select(c => c.Key).OrderBy(k => k));
                return $"Object({keys})";
            }
            if (node.Type == JsonNodeType.Array) 
                return $"Array[{node.Children.Count(c => !c.IsComment && !c.IsOrphanContainer)}]";
            
            var valPreview = node.Value?.Substring(0, Math.Min(12, node.Value?.Length ?? 0)) ?? "";
            return $"{node.Type}:{valPreview}";
        }

        private string GetRelativeSiblingSignature(JsonNodeModel? parent, int currentIndex, int offset)
        {
            if (parent == null || currentIndex < 0) return string.Empty;
            
            var siblings = parent.Children.Where(c => !c.IsComment && !c.IsOrphanContainer).ToList();
            var realIndex = siblings.IndexOf(parent.Children[currentIndex]);
            var targetIndex = realIndex + offset;
            
            if (targetIndex >= 0 && targetIndex < siblings.Count)
            {
                return GenerateNodeSignature(siblings[targetIndex]);
            }
            return "BOUND";
        }

        public void ReattachComments(JsonNodeModel rootNode, List<CommentAnchor> comments)
        {
            var orphanedComments = new List<CommentAnchor>();

            foreach (var comment in comments)
            {
                var target = ResolveAnchor(rootNode, comment);
                if (target != null)
                {
                    var commentNode = new JsonNodeModel
                    {
                        Id = string.IsNullOrEmpty(comment.Id) ? Guid.NewGuid().ToString("N") : comment.Id,
                        Key = _localizationService.T("defaults.commentKey"),
                        Value = comment.CommentText,
                        Type = JsonNodeType.String,
                        IsComment = true,
                        IsExpanded = true
                    };
                    commentNode.Parent = target;
                    target.Children.Insert(0, commentNode); // Insert at top
                }
                else
                {
                    orphanedComments.Add(comment);
                }
            }

            if (orphanedComments.Count > 0)
            {
                var orphanContainer = rootNode.Children.FirstOrDefault(c => c.IsOrphanContainer);
                if (orphanContainer == null)
                {
                    orphanContainer = new JsonNodeModel
                    {
                        Key = _localizationService.T("comments.orphanContainer"),
                        Value = string.Empty,
                        Type = JsonNodeType.Object,
                        IsOrphanContainer = true,
                        IsExpanded = true
                    };
                    orphanContainer.Parent = rootNode;
                    rootNode.Children.Add(orphanContainer);
                }

                foreach (var orphan in orphanedComments)
                {
                    var commentNode = new JsonNodeModel
                    {
                        Id = string.IsNullOrEmpty(orphan.Id) ? Guid.NewGuid().ToString("N") : orphan.Id,
                        Key = $"{_localizationService.T("defaults.commentKey")} {orphan.PrimaryPath}",
                        Value = orphan.CommentText,
                        Type = JsonNodeType.String,
                        IsComment = true,
                        IsExpanded = true
                    };
                    commentNode.Parent = orphanContainer;
                    orphanContainer.Children.Add(commentNode);
                }
            }
        }

        private JsonNodeModel? ResolveAnchor(JsonNodeModel rootNode, CommentAnchor anchor)
        {
            // Try exact path first
            var target = FindNodeByPath(rootNode, anchor.PrimaryPath);
            if (target != null && target.Key == anchor.ParentKeyName)
            {
                // If signature AND neighbors match, we are certain.
                // For array items (Key=""), we require neighbor confirmation to avoid offset errors.
                var sigMatch = GenerateNodeSignature(target) == anchor.SelfSignature;
                var neighborMatch = string.IsNullOrEmpty(anchor.ParentKeyName) ? 
                                    (GetRelativeSiblingSignature(target.Parent, target.Parent?.Children.IndexOf(target) ?? -1, -1) == anchor.PrevSiblingSignature &&
                                     GetRelativeSiblingSignature(target.Parent, target.Parent?.Children.IndexOf(target) ?? -1, 1) == anchor.NextSiblingSignature)
                                    : true;

                if (sigMatch && neighborMatch)
                    return target;
            }

            // Drift resolution
            var candidates = new List<JsonNodeModel>();
            FindCandidatesByKey(rootNode, anchor.ParentKeyName, candidates);

            JsonNodeModel? bestMatch = null;
            int maxScore = -1;

            foreach (var candidate in candidates)
            {
                int score = 0;
                
                // Score 1: Self signature match (VITAL)
                if (GenerateNodeSignature(candidate) == anchor.SelfSignature) score += 15;

                // Score 2: Neighbors match (HIGH WEIGHT for Arrays)
                if (GetRelativeSiblingSignature(candidate.Parent, candidate.Parent?.Children.IndexOf(candidate) ?? -1, -1) == anchor.PrevSiblingSignature) score += 5;
                if (GetRelativeSiblingSignature(candidate.Parent, candidate.Parent?.Children.IndexOf(candidate) ?? -1, 1) == anchor.NextSiblingSignature) score += 5;

                // Score 3: Siblings hash similarity
                var currentHash = GenerateSiblingsHash(candidate.Parent);
                if (currentHash == anchor.SiblingsHash) score += 5;

                // Score 4: Ancestor chain matching
                var currentChain = GetAncestorChain(candidate);
                int chainMatch = 0;
                for (int i = 0; i < Math.Min(currentChain.Count, anchor.AncestorChain.Count); i++)
                {
                    if (currentChain[i] == anchor.AncestorChain[i]) chainMatch++;
                }
                score += (chainMatch * 2);

                if (score > maxScore)
                {
                    maxScore = score;
                    bestMatch = candidate;
                }
            }

            // Requires significant confidence now that we have neighbors
            if (maxScore >= 10)
            {
                return bestMatch;
            }

            return null;
        }

        private JsonNodeModel? FindNodeByPath(JsonNodeModel rootNode, string path)
        {
            if (string.IsNullOrEmpty(path)) return rootNode;

            var parts = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            
            // Skip root prefix if it matches
            int startIdx = 0;
            if (parts.Length > 0 && parts[0] == rootNode.Key)
            {
                startIdx = 1;
            }

            var current = rootNode;
            for (int i = startIdx; i < parts.Length; i++)
            {
                var part = parts[i];
                if (part.EndsWith("]"))
                {
                    var openBracket = part.IndexOf('[');
                    var name = part.Substring(0, openBracket);
                    var indexStr = part.Substring(openBracket + 1).TrimEnd(']');
                    
                    if (current.Key != name && !(i == 0 && name == rootNode.Key)) return null;

                    if (int.TryParse(indexStr, out int index) && index >= 0 && index < current.Children.Count)
                    {
                        current = current.Children[index];
                    }
                    else
                    {
                        return null;
                    }
                }
                else
                {
                    var child = current.Children.FirstOrDefault(c => c.Key == part);
                    if (child == null) return null;
                    current = child;
                }
            }

            return current;
        }

        private void FindCandidatesByKey(JsonNodeModel node, string keyName, List<JsonNodeModel> candidates)
        {
            if (node.Key == keyName)
            {
                candidates.Add(node);
            }
            foreach (var child in node.Children)
            {
                FindCandidatesByKey(child, keyName, candidates);
            }
        }

        private List<string> GetAncestorChain(JsonNodeModel node)
        {
            var chain = new List<string>();
            var current = node;
            while (current != null)
            {
                chain.Insert(0, current.Key);
                current = current.Parent;
            }
            return chain;
        }
    }
}
