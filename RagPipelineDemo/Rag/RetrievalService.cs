using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace RagPipelineDemo.Rag
{
    public sealed class RetrievalService(EmbeddingAndIndexService indexService)
    {
        public string RewriteQuery(string query)
        {
            return query.Trim().Replace("carry over", "carry-over annual leave", StringComparison.OrdinalIgnoreCase);
        }

        // Hàm tách chuỗi thành tập hợp các từ có nghĩa (độ dài > 2 ký tự)
        private static HashSet<string> Tokenize(string text) =>
            text.ToLowerInvariant()
                .Split([' ', ',', '.', ':', ';', '?', '!', '(', ')', '-'], StringSplitOptions.RemoveEmptyEntries)
                .Where(t => t.Length > 2)
                .ToHashSet();

        // Hàm tính tỷ lệ từ khóa của câu hỏi xuất hiện trong nội dung chunk
        private static double KeywordOverlapScore(HashSet<string> q, HashSet<string> doc)
        {
            // Nếu câu hỏi không có từ khóa hợp lệ thì trả về 0
            if (q.Count == 0) return 0;
            // Đếm số từ khóa của câu hỏi có mặt trong chunk
            int hit = q.Count(doc.Contains);
            // Trả về tỷ lệ trùng khớp (từ 0.0 đến 1.0)
            return (double)hit / q.Count;
        }

        //Du iieu tra ve tu vector database => Co diem de danh gia doan van nao la phu hop nhat voi truy van
        public IReadOnlyList<RetrievalResult> Retrieve(string query, int topK = 2,Dictionary<string,string>? metadataFilter = null)
        {
            var rewritten = RewriteQuery(query); 

            var queryVec = indexService.Embed(rewritten); // truy van da viet lai bang embedding vector

            var queryTokens = Tokenize(rewritten);
            //cham diem tung ung vien bang Hydrid Search + Reranking
            var candidates = indexService.QueryWithFilter(metadataFilter); // truy van co filter metadata

            var scored = candidates.Select(item =>
            {
                // Tính điểm tương đồng ngữ nghĩa bằng vector
                double vecScore = EmbeddingAndIndexService.CosineSimilarity(queryVec, item.Embedding);

                // Tính điểm khớp từ khóa (mô phỏng BM25)
                double bm25Approx = KeywordOverlapScore(queryTokens, Tokenize(item.Chunk.Content));

                // Kết hợp điểm lai: 70% ngữ nghĩa + 30% từ khóa chính xác
                double hybrid = 0.7 * vecScore + 0.3 * bm25Approx;

                // Điểm cộng Reranking giả lập (ưu tiên nhẹ nguồn wiki chính thống; thực tế dùng Cross-Encoder)
                double rerankBoost = item.Chunk.Metadata.GetValueOrDefault("source") == "wiki" ? 0.03 : 0.0;
                // Trả về đối tượng kết quả kèm đầy đủ các điểm thành phần
                return new RetrievalResult(item.Chunk, vecScore, bm25Approx, hybrid + rerankBoost);
            }).OrderByDescending(r => r.FinalScore)               // Sắp xếp giảm dần theo điểm tổng hợp
              .Take(topK)                                         // Chỉ lấy Top-K kết quả cao nhất
              .ToList();                                          // Chuyển sang danh sách cụ thể

            // Trả về danh sách kết quả đã xếp hạng
            return scored;
        }
    }
}
