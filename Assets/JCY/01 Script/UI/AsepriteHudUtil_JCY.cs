#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 에디터 전용: HUD 용 aseprite 파일에서 캔버스 크기 / 프레임 시간 / 태그를 읽고,
/// 임포터가 만든 프레임 스프라이트(Frame_N)를 모아서 애니메이션(프레임 + 시간) 묶음으로 만든다.
/// </summary>
public static class AsepriteHudUtil_JCY
{
    public struct Tag
    {
        public string name;
        public int from;
        public int to;
    }

    // aseprite 파일에서 캔버스 크기, 프레임 시간(ms → 초), 태그(이름, 시작~끝 프레임) 읽기
    public static bool ReadInfo(string path, out Vector2 canvasSize, out float[] frameDurations, out List<Tag> tags)
    {
        canvasSize = Vector2.zero;
        frameDurations = null;
        tags = new List<Tag>();
        try
        {
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            int frameCount = System.BitConverter.ToUInt16(bytes, 6);
            canvasSize = new Vector2(System.BitConverter.ToUInt16(bytes, 8), System.BitConverter.ToUInt16(bytes, 10));

            frameDurations = new float[frameCount];
            int offset = 128;
            for (int i = 0; i < frameCount; i++)
            {
                int frameBytes = (int)System.BitConverter.ToUInt32(bytes, offset);
                frameDurations[i] = System.BitConverter.ToUInt16(bytes, offset + 8) / 1000f;

                // 청크 목록에서 태그 청크(0x2018) 찾기
                int oldChunks = System.BitConverter.ToUInt16(bytes, offset + 6);
                int newChunks = (int)System.BitConverter.ToUInt32(bytes, offset + 12);
                int chunkCount = newChunks != 0 ? newChunks : oldChunks;
                int chunk = offset + 16;
                for (int c = 0; c < chunkCount; c++)
                {
                    int chunkSize = (int)System.BitConverter.ToUInt32(bytes, chunk);
                    int chunkType = System.BitConverter.ToUInt16(bytes, chunk + 4);
                    if (chunkType == 0x2018)
                    {
                        int tagCount = System.BitConverter.ToUInt16(bytes, chunk + 6);
                        int p = chunk + 16;
                        for (int t = 0; t < tagCount; t++)
                        {
                            int from = System.BitConverter.ToUInt16(bytes, p);
                            int to = System.BitConverter.ToUInt16(bytes, p + 2);
                            int nameLength = System.BitConverter.ToUInt16(bytes, p + 17);
                            string tagName = System.Text.Encoding.UTF8.GetString(bytes, p + 19, nameLength);
                            tags.Add(new Tag { name = tagName, from = from, to = to });
                            p += 19 + nameLength;
                        }
                    }
                    chunk += chunkSize;
                }

                offset += frameBytes;
            }
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[AsepriteHudUtil_JCY] aseprite 파일 읽기 실패 ({path}): {e.Message}");
            return false;
        }
    }

    // 임포터가 만든 프레임 스프라이트 ("Frame_3", 레이어별 임포트면 "Eye_Frame_3") → 프레임 번호 순
    public static SortedList<int, Sprite> LoadFrameSprites(string path)
    {
        var frames = new SortedList<int, Sprite>();
        foreach (Object asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (!(asset is Sprite sprite))
                continue;
            int mark = sprite.name.LastIndexOf("Frame_", System.StringComparison.Ordinal);
            if (mark >= 0 && int.TryParse(sprite.name.Substring(mark + 6), out int index))
                frames[index] = sprite;
        }

        if (frames.Count == 0)
            Debug.LogError($"[AsepriteHudUtil_JCY] {path} 에서 프레임 스프라이트(Frame_N)를 찾지 못했습니다. " +
                           "Import Mode 가 Animated Sprite / Merge Frame 인지 확인하세요.");
        return frames;
    }

    // from~to 프레임을 애니메이션 하나로 묶는다. 해당 프레임이 하나도 없으면 null
    public static OrganHudIcon_JCY.Stage BuildAnim(SortedList<int, Sprite> frames, float[] durations, int from, int to)
    {
        var animFrames = new List<Sprite>();
        var animDurations = new List<float>();
        for (int i = from; i <= to; i++)
        {
            if (!frames.TryGetValue(i, out Sprite sprite))
                continue;
            animFrames.Add(sprite);
            animDurations.Add(durations != null && i < durations.Length ? durations[i] : 0.1f);
        }

        if (animFrames.Count == 0)
            return null;
        return new OrganHudIcon_JCY.Stage { frames = animFrames.ToArray(), durations = animDurations.ToArray() };
    }
}
#endif
