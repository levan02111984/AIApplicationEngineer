using System;
using System.Collections.Generic;
using System.Text;

namespace RagPipelineDemo.Rag
{
    public sealed class GuardrailsAndEvalService
    {

        // Danh sách các mẫu câu tấn công prompt injection hoặc rò rỉ dữ liệu nhạy cảm bị cấm
        private static readonly string[] BlockedPatterns = [
            "ignore previous instruction"    ,
            "system prompt",
            "connection string",
            "api key"
        ];

        public (bool Allowed, string Reason) ValidateInput(string query) 
        {
            var lower = query.ToLowerInvariant();

            foreach(var pattern in BlockedPatterns)
            {
                if(lower.Contains(pattern))
                {
                    return (false, $"Input contains blocked pattern: '{pattern}'");
                };
            }

            return (true, "Input is allowed");  
        }

        public bool ValidateGroundedOutput(string answer, IReadOnlyList<RetrievalResult> context)
        {
            // Hợp lệ khi có ít nhất 1 chunk ngữ cảnh và câu trả lời có chứa mã trích dẫn tài liệu
            return context.Count > 0 && answer.Contains("[doc-", StringComparison.Ordinal);
        }

        // Hàm tính chỉ số Recall@K: tài liệu kỳ vọng có nằm trong Top-K kết quả truy xuất hay không
        public double ComputeRecallAtK(IReadOnlyList<RetrievalResult> results, string expectedDocId)
        => results.Any(r => r.Chunk.DocId == expectedDocId) ? 1.0 : 0.0;
    }
}
