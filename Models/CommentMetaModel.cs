using System.Collections.Generic;

namespace JsonLens.Models
{
    public class CommentMetaFile
    {
        public string OriginalFilePath { get; set; } = string.Empty;
        public List<CommentAnchor> Comments { get; set; } = new();
    }

    public class CommentAnchor
    {
        public string Id { get; set; } = string.Empty;
        public string CommentText { get; set; } = string.Empty;
        
        // Multi-dimensional contextual features
        public string PrimaryPath { get; set; } = string.Empty;
        public string ParentKeyName { get; set; } = string.Empty;
        public List<string> AncestorChain { get; set; } = new();
        public string SiblingsHash { get; set; } = string.Empty;
        public string SelfSignature { get; set; } = string.Empty;
        public string PrevSiblingSignature { get; set; } = string.Empty;
        public string NextSiblingSignature { get; set; } = string.Empty;
    }
}
