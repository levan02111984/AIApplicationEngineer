using System;
using System.Collections.Generic;
using System.Text;
/// <summary>
///  
namespace RagPipelineDemo.Rag
{
    public sealed class ChunkingService
    {
        // Hàm cắt danh sách tài liệu thô thành các chunk với kích thước và độ gối đầu tùy chỉnh
        public IReadOnlyList<DocumentChunk> Chunk(
            IReadOnlyList<RawDocument> docs,        
            int chunkSize = 180,                    
            int overlap = 40)                       
        {
            
            var chunks = new List<DocumentChunk>();

            
            foreach (var doc in docs)
            {
            
                var normalized = string.Join(" ", doc.Content.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            
                if (normalized.Length == 0) continue;

            
                int step = Math.Max(1, chunkSize - overlap);
            
                int index = 0;

            
                for (int start = 0; start < normalized.Length; start += step)
                {
            
                    int len = Math.Min(chunkSize, normalized.Length - start);
            
                    var slice = normalized.Substring(start, len).Trim();

            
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
