using System;
using System.Collections.Generic;
using System.Text;

namespace RagPipelineDemo.Rag
{
    public sealed class ChunkingService
    {
        // Hàm cắt danh sách tài liệu thô thành các chunk với kích thước và độ gối đầu tùy chỉnh
        public IReadOnlyList<DocumentChunk> Chunk(
            IReadOnlyList<RawDocument> docs,        // Danh sách tài liệu đầu vào
            int chunkSize = 180,                    // Độ dài tối đa (số ký tự) của mỗi chunk
            int overlap = 40)                       // Số ký tự gối đầu giữa 2 chunk liên tiếp để giữ ngữ cảnh
        {
            // Khởi tạo danh sách chứa tất cả các chunk kết quả
            var chunks = new List<DocumentChunk>();

            // Duyệt qua từng tài liệu trong danh sách đầu vào
            foreach (var doc in docs)
            {
                // Chuẩn hóa khoảng trắng: loại bỏ khoảng trắng thừa/xuống dòng liên tiếp
                var normalized = string.Join(" ", doc.Content.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                // Nếu tài liệu rỗng sau khi chuẩn hóa thì bỏ qua
                if (normalized.Length == 0) continue;

                // Tính bước nhảy cho cửa sổ trượt (tối thiểu là 1 để tránh vòng lặp vô hạn)
                int step = Math.Max(1, chunkSize - overlap);
                // Biến đếm chỉ số chunk trong tài liệu hiện tại
                int index = 0;

                // Trượt cửa sổ từ đầu đến hết chuỗi văn bản theo từng bước nhảy
                for (int start = 0; start < normalized.Length; start += step)
                {
                    // Tính độ dài thực tế của đoạn cắt (không vượt quá phần còn lại của chuỗi)
                    int len = Math.Min(chunkSize, normalized.Length - start);
                    // Cắt chuỗi con và loại bỏ khoảng trắng thừa ở hai đầu
                    var slice = normalized.Substring(start, len).Trim();

                    // Sao chép metadata từ tài liệu gốc và bổ sung tiêu đề, loại nguồn
                    var meta = new Dictionary<string, string>(doc.Metadata)
                    {
                        ["title"] = doc.Title,              // Lưu tiêu đề tài liệu gốc
                        ["source"] = doc.SourceType         // Lưu loại nguồn (wiki, sql, pdf...)
                    };

                    // Tạo đối tượng DocumentChunk mới và thêm vào danh sách kết quả
                    chunks.Add(new DocumentChunk(
                        ChunkId: $"{doc.Id}#c{index}",       // Tạo ID dạng doc-1#c0, doc-1#c1...
                        DocId: doc.Id,                      // Gắn ID tài liệu gốc
                        Index: index,                       // Lưu thứ tự chunk
                        Content: slice,                     // Lưu nội dung đã cắt
                        Metadata: meta                      // Lưu bộ metadata đầy đủ
                    ));

                    // Tăng chỉ số chunk lên 1
                    index++;
                    // Nếu đã chạm tới cuối văn bản thì dừng vòng lặp cắt
                    if (start + len >= normalized.Length) break;
                }
            }

            // Trả về danh sách toàn bộ các chunk đã tạo
            return chunks;
        }
    }
}
