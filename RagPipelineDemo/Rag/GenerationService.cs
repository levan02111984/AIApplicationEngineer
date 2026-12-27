using System;
using System.Collections.Generic;
using System.Text;

namespace RagPipelineDemo.Rag
{
    public sealed class GenerationService
    {
        public RagAnswer Generate(string question, IReadOnlyList<RetrievalResult> context, double elapsedMs)
        {
            // Bước 1: Ghép các chunk thành khối ngữ cảnh có gắn nhãn ID và tiêu đề
            var assembledContext = string.Join("\n", context.Select(c =>
                $"[{c.Chunk.ChunkId}] ({c.Chunk.Metadata.GetValueOrDefault("title")}): {c.Chunk.Content}"));

            // Bước 2: Lấy nội dung của 2 chunk điểm cao nhất để tổng hợp câu trả lời mẫu
            // (Ở production, bạn truyền question + assembledContext vào API của GPT/Claude/Gemini/Llama với Temperature thấp)
            var topSnippets = string.Join(" ", context.Take(2).Select(c => c.Chunk.Content));
            // Lấy danh sách mã chunk duy nhất để làm trích dẫn (Citations)
            var citations = context.Select(c => c.Chunk.ChunkId).Distinct().ToList();

            // Nếu không tìm thấy ngữ cảnh phù hợp thì từ chối trả lời bịa đặt; ngược lại trả lời kèm trích dẫn
            var answer = context.Count == 0
                ? "I do not have enough grounded context to answer this question."
                : $"Based on retrieved sources: {topSnippets} Citations: {string.Join(", ", citations.Select(id => $"[{id}]"))}";

            // Ước tính số token tiêu thụ (quy tắc xấp xỉ 1 token ~ 4 ký tự tiếng Anh)
            int estimatedTokens = (question.Length + assembledContext.Length + answer.Length) / 4;

            // Đóng gói và trả về kết quả hoàn chỉnh kèm thông số giám sát
            return new RagAnswer(question, answer, citations, elapsedMs, estimatedTokens);
        }
    }
}
