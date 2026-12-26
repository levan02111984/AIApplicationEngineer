using System;
using System.Collections.Generic;
using System.Text;

namespace RagPipelineDemo.Rag
{


    //Stage 1 : Du lieu tho dua vao
    public sealed record RawDocument(
        string Id,
        string SourceType, //pdf, web , sql , wiki , file
        string Title,
        string Content,
        Dictionary<string, string> Metadata
    );


    //Stage 2 : Tach du lieu ra thanh cac doan nho => Doan van dai chia ra de chuan bi nhung
    public sealed record DocumentChunk(
        string ChunkId,
        string DocId,
        int Index,
        string Content,
        Dictionary<string, string> Metadata
    );

    //Dung de chuyen thanh vector đe nhung vao vector database
    public sealed record IndexedChunk(
        DocumentChunk Chunk,
        float[] Embedding
    );


    //Ket qua du lieu tra ve => Co diem de danh gia doan van nao la phu hop nhat voi truy van
    public sealed record RetrievalResult(
        DocumentChunk Chunk,
        double VectorScore,
        double KeyworkScore,
        double FinalScore
    );

    public sealed record RagAnswer(
        string Question,
        string Answer,
        IReadOnlyList<string> Citations,
        double LatencyMs,
        int EstimatedTokens
     );
}
