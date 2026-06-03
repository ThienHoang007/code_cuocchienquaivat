using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class CharacterManager : Singleton<CharacterManager>
{
    public class Group
    {
        public List<Character> characters = new();
        public List<Enemy> enemys = new();

        public Character CharacterBest;
        public Enemy EnemyBest;
    }
    private List<Group> groups = new();

    public List<Character> characters = new();
    public List<Enemy> enemies = new();

    [SerializeField] private LayerMask layerCharacter, layerEnemy;
    private bool isUpdateGroup = true;

    // ==== Grouping (NEW) ====
    [Header("Grouping (new logic)")]
    [SerializeField] private bool seedIfEmpty = true; // bật/tắt gieo 1 group khi chưa có group nào
    private readonly List<Character> _pendingChars = new();
    private readonly List<Enemy> _pendingEnes = new();
    
    // Scratch pool cho tìm kiếm nhanh
    private readonly List<Character> _aliveCharsPool = new();
    private readonly List<Enemy> _aliveEnesPool = new();

    protected override void Awake()
    {
        base.Awake();
    }

    // Update is called once per frame
    void Update()
    {
        if (!GameManager.Instance.isPlaying)
        {
            isUpdateGroup = true;
            return;
        }

        if (isUpdateGroup)
        {
            GameUtils.CleanNullsInPlace(enemies);
            GameUtils.CleanNullsInPlace(characters);
            groups = BuildGroups_NoSolo(characters, enemies);
            isUpdateGroup = false;
        }
        ControllerGroup();
        GameManager.Instance.CheckWinLose();
    }
    public void CleanListCharacter()
    {
        GameUtils.CleanNullsInPlace(characters);
    }
    public int GetCountCharacter()
    {
        GameUtils.CleanNullsInPlace(characters); return characters.Count;
    }
    public void SetCharacterAndEnemiIdle()
    {
        foreach (var c in characters)
        {
            if (c != null && c.currentState != CharacterState.Die) c.Idle();
        }

        foreach (var e in enemies)
        {
            if (e != null && e.currentState != CharacterState.Die) e.Idle();
        }
    }
    #region ControllerGame
    public List<Group> BuildGroups_NoSolo(List<Character> allCharacters, List<Enemy> allEnemies)
    {
        // Lọc hợp lệ
        if (allCharacters == null || allEnemies == null) return new List<Group>();
        var chars = allCharacters.Where(c => c != null && c.gameObject.activeInHierarchy).ToList();
        var ens = allEnemies.Where(e => e != null && e.gameObject.activeInHierarchy).ToList();
        if (chars.Count == 0 && ens.Count == 0) return new List<Group>();

        // Kết quả + map ngược
        var result = new List<Group>(Mathf.Max(1, Mathf.Min(chars.Count, ens.Count)));
        var charToGroup = new Dictionary<Character, Group>(chars.Count);
        var eneToGroup = new Dictionary<Enemy, Group>(ens.Count);

        // Dọn pending cũ (nếu object đã bị destroy / inactive)
        GameUtils.CleanNullsInPlace(_pendingChars);
        GameUtils.CleanNullsInPlace(_pendingEnes);

        // Bộ nhớ tạm trong lượt build này
        var usedChars = new HashSet<Character>();
        var usedEnes = new HashSet<Enemy>();

        // ----------------------------------------------------
        // 1) PASS TỪ PHÍA CHARACTER: bắn ray → cặp ngay nếu trúng
        //    nếu không trúng → cố gắng nhập group của "character gần nhất đã có group"
        //    nếu chưa có group nào → đẩy vào pending
        // ----------------------------------------------------
        foreach (var c in chars)
        {
            if (c == null || usedChars.Contains(c)) continue;

            var hit = Physics2D.Raycast(c.transform.position, Vector2.right, 100f, layerEnemy);
            if (hit.collider != null && hit.collider.TryGetComponent(out Enemy eHit) && eHit != null)
            {
                // Có enemy ở phía trước → ưu tiên lập group/cộng group
                Group g = null;

                // Nếu enemy đã có group (hiếm trong pass này) → nhập vào group đó
                if (!eneToGroup.TryGetValue(eHit, out g))
                {
                    // Nếu character đã có group (càng hiếm) → dùng lại
                    if (!charToGroup.TryGetValue(c, out g))
                    {
                        g = new Group();
                        result.Add(g);
                    }
                }

                if (!g.characters.Contains(c)) g.characters.Add(c);
                if (!g.enemys.Contains(eHit)) g.enemys.Add(eHit);

                charToGroup[c] = g;
                eneToGroup[eHit] = g;

                usedChars.Add(c);
                usedEnes.Add(eHit);
            }
            else
            {
                // Không trúng ray: tìm "character gần nhất đã có group"
                var anchor = FindNearestCharacterWithGroup(c, charToGroup.Keys);
                if (anchor != null)
                {
                    var g = charToGroup[anchor];
                    if (!g.characters.Contains(c)) g.characters.Add(c);
                    charToGroup[c] = g;
                    usedChars.Add(c);
                }
                else
                {
                    // Chưa có group nào để nhập → đưa vào hàng đợi
                    if (!_pendingChars.Contains(c)) _pendingChars.Add(c);
                }
            }
        }

        // ----------------------------------------------------
        // 2) PASS TỪ PHÍA ENEMY: tương tự, nhưng anchor theo "character đã có group"
        // ----------------------------------------------------
        foreach (var e in ens)
        {
            if (e == null || usedEnes.Contains(e)) continue;

            var hit = Physics2D.Raycast(e.transform.position, Vector2.left, 100f, layerCharacter);
            if (hit.collider != null && hit.collider.TryGetComponent(out Character cHit) && cHit != null)
            {
                Group g = null;
                // Nếu character trúng ray đã có group → nhập enemy vào group đó
                if (!charToGroup.TryGetValue(cHit, out g))
                {
                    // Character chưa có group → tạo group mới (kể cả khi cHit chưa used)
                    g = new Group();
                    g.characters.Add(cHit);
                    result.Add(g);
                    charToGroup[cHit] = g;
                    usedChars.Add(cHit);
                }

                if (!g.enemys.Contains(e)) g.enemys.Add(e);
                eneToGroup[e] = g;
                usedEnes.Add(e);
            }
            else
            {
                // Không trúng ray: tìm character đã có group gần nhất để nhập
                var anchor = FindNearestCharacterWithGroup(e, charToGroup.Keys);
                if (anchor != null)
                {
                    var g = charToGroup[anchor];
                    if (!g.enemys.Contains(e)) g.enemys.Add(e);
                    eneToGroup[e] = g;
                    usedEnes.Add(e);
                }
                else
                {
                    if (!_pendingEnes.Contains(e)) _pendingEnes.Add(e);
                }
            }
        }

        // ----------------------------------------------------
        // 3) FLUSH PENDING: Nếu đã có group, nhập dần những thằng pending vào
        // ----------------------------------------------------
        if (result.Count > 0)
        {
            // Chars pending → nhập theo "character anchor gần nhất có group"
            for (int i = _pendingChars.Count - 1; i >= 0; --i)
            {
                var c = _pendingChars[i];
                if (c == null || !c.gameObject.activeInHierarchy) { _pendingChars.RemoveAt(i); continue; }
                if (charToGroup.ContainsKey(c)) { _pendingChars.RemoveAt(i); continue; }

                var anchor = FindNearestCharacterWithGroup(c, charToGroup.Keys);
                if (anchor != null)
                {
                    var g = charToGroup[anchor];
                    if (!g.characters.Contains(c)) g.characters.Add(c);
                    charToGroup[c] = g;
                    _pendingChars.RemoveAt(i);
                }
            }

            // Enemies pending → nhập theo “character anchor”
            for (int i = _pendingEnes.Count - 1; i >= 0; --i)
            {
                var e = _pendingEnes[i];
                if (e == null || !e.gameObject.activeInHierarchy) { _pendingEnes.RemoveAt(i); continue; }
                if (eneToGroup.ContainsKey(e)) { _pendingEnes.RemoveAt(i); continue; }

                var anchor = FindNearestCharacterWithGroup(e, charToGroup.Keys);
                if (anchor != null)
                {
                    var g = charToGroup[anchor];
                    if (!g.enemys.Contains(e)) g.enemys.Add(e);
                    eneToGroup[e] = g;
                    _pendingEnes.RemoveAt(i);
                }
            }
        }

        // ----------------------------------------------------
        // 4) (tuỳ chọn) SEED nếu vẫn chưa có group nào nhưng cả 2 bên đều đang tồn tại
        //    Giúp vòng chơi không “đứng hình” khi tất cả đều chờ pending.
        // ----------------------------------------------------
        if (seedIfEmpty && result.Count == 0 && chars.Count > 0 && ens.Count > 0)
        {
            // Lấy c, e gần nhau nhất để gieo 1 group
            Character seedC = null; Enemy seedE = null;
            float best = float.PositiveInfinity;
            foreach (var c in chars)
            {
                if (c == null) continue;
                var cp = GetWorldPos(c);
                foreach (var e in ens)
                {
                    if (e == null) continue;
                    float d = Vector2.SqrMagnitude(GetWorldPos(e) - cp);
                    if (d < best)
                    {
                        best = d; seedC = c; seedE = e;
                    }
                }
            }

            if (seedC != null && seedE != null)
            {
                var g = new Group();
                g.characters.Add(seedC);
                g.enemys.Add(seedE);
                result.Add(g);
                charToGroup[seedC] = g;
                eneToGroup[seedE] = g;

                usedChars.Add(seedC);
                usedEnes.Add(seedE);

                // Sau khi seed xong, thử flush pending nhanh 1 lần
                // (đỡ đợi frame sau mới gom nhóm)
                // CHAR pending
                for (int i = _pendingChars.Count - 1; i >= 0; --i)
                {
                    var c = _pendingChars[i];
                    if (c == null || !c.gameObject.activeInHierarchy) { _pendingChars.RemoveAt(i); continue; }
                    var anchor = FindNearestCharacterWithGroup(c, charToGroup.Keys);
                    if (anchor != null)
                    {
                        var gg = charToGroup[anchor];
                        if (!gg.characters.Contains(c)) gg.characters.Add(c);
                        charToGroup[c] = gg;
                        _pendingChars.RemoveAt(i);
                    }
                }
                // ENEMY pending
                for (int i = _pendingEnes.Count - 1; i >= 0; --i)
                {
                    var e = _pendingEnes[i];
                    if (e == null || !e.gameObject.activeInHierarchy) { _pendingEnes.RemoveAt(i); continue; }
                    var anchor = FindNearestCharacterWithGroup(e, charToGroup.Keys);
                    if (anchor != null)
                    {
                        var gg = charToGroup[anchor];
                        if (!gg.enemys.Contains(e)) gg.enemys.Add(e);
                        eneToGroup[e] = gg;
                        _pendingEnes.RemoveAt(i);
                    }
                }
            }
        }

        // 5) cập nhật best cho từng group
        foreach (var g in result) UpdateBestForGroup(g);

        return result;
    }
    private Character FindNearestCharacterWithGroup(Character query, IEnumerable<Character> anchors)
    {
        if (query == null || anchors == null) return null;
        var qp = GetWorldPos(query);
        float best = float.PositiveInfinity;
        Character pick = null;

        foreach (var a in anchors)
        {
            if (a == null || !a.gameObject.activeInHierarchy) continue;
            float d = Vector2.SqrMagnitude(GetWorldPos(a) - qp);
            if (d < best) { best = d; pick = a; }
        }
        return pick;
    }

    private Character FindNearestCharacterWithGroup(Enemy query, IEnumerable<Character> anchors)
    {
        if (query == null || anchors == null) return null;
        var qp = GetWorldPos(query);
        float best = float.PositiveInfinity;
        Character pick = null;

        foreach (var a in anchors)
        {
            if (a == null || !a.gameObject.activeInHierarchy) continue;
            float d = Vector2.SqrMagnitude(GetWorldPos(a) - qp);
            if (d < best) { best = d; pick = a; }
        }
        return pick;
    }

    #region Helpers
    // ===== Helpers không dùng dynamic / Microsoft.CSharp =====
    private static Transform GetParent(Character c)
    {
        if (c == null) return null;
        // Ưu tiên transformParent nếu có, fallback về transform thường
        var tpField = c.transformParent; // giả định bạn có field này
        return tpField != null ? tpField : c.transform;
    }

    private static Transform GetParent(Enemy e)
    {
        if (e == null) return null;
        var tpField = e.transformParent; // giả định bạn có field này
        return tpField != null ? tpField : e.transform;
    }

    private static Vector2 GetWorldPos(Character c)
    {
        var t = GetParent(c);
        return t != null ? (Vector2)t.position : Vector2.zero;
    }

    private static Vector2 GetWorldPos(Enemy e)
    {
        var t = GetParent(e);
        return t != null ? (Vector2)t.position : Vector2.zero;
    }

    private static float GetPosX(Character c)
    {
        var t = GetParent(c);
        return t != null ? t.position.x : 0f;
    }

    private static float GetPosX(Enemy e)
    {
        var t = GetParent(e);
        return t != null ? t.position.x : 0f;
    }

    // Giữ nguyên hàm của bạn (hoặc dùng bản này nếu muốn gọn):
    private void UpdateBestForGroup(Group g)
    {
        g.CharacterBest = null;
        g.EnemyBest = null;

        float maxX = float.NegativeInfinity;
        if (g.characters != null)
        {
            foreach (var c in g.characters)
            {
                if (c == null || !c.gameObject.activeSelf || c.currentState == CharacterState.Die) continue;
                float x = GetPosX(c);
                if (x > maxX)
                {
                    maxX = x;
                    g.CharacterBest = c;
                }
            }
        }

        float minX = float.PositiveInfinity;
        if (g.enemys != null)
        {
            foreach (var e in g.enemys)
            {
                if (e == null || !e.gameObject.activeSelf || e.currentState == CharacterState.Die) continue;
                float x = GetPosX(e);
                if (x < minX)
                {
                    minX = x;
                    g.EnemyBest = e;
                }
            }
        }
    }
    #endregion

    #region Controller Group
    void ControllerGroup()
    {
        // ===== 0) DỌN NHÓM & GỘP AN TOÀN (DUYỆT NGƯỢC) =====
        for (int gi = groups.Count - 1; gi >= 0; gi--)
        {
            var g = groups[gi];
            if (g == null) { groups.RemoveAt(gi); continue; }

            // Dọn null/Die/inactive
            PruneGroupInPlace(g);
            UpdateBestForGroup(g);

            // Xoá group rỗng hoàn toàn
            bool noChar = (g.characters == null || g.characters.Count == 0);
            bool noEne = (g.enemys == null || g.enemys.Count == 0);
            if (noChar && noEne) { groups.RemoveAt(gi); continue; }

            // Nếu chỉ còn 1 phía, gộp NGAY (an toàn do duyệt ngược)
            if (noEne && !noChar)
            {
                MergeGroupToNearestEnemy(g);
                continue; // nhóm g đã bị remove bên trong merge
            }
            if (noChar && !noEne)
            {
                MergeGroupToNearestCharacter(g);
                continue;
            }
        }

        if (groups.Count == 0) return;

        // ===== 1) XÂY POOLS CHO TÌM NEAREST TOÀN CỤC =====
        RebuildAlivePools();
        if (_aliveCharsPool.Count == 0 || _aliveEnesPool.Count == 0) return;

        // ===== 2) ĐIỀU KHIỂN THEO NHÓM (FOR thay vì foreach để chắc chắn) =====
        for (int gi = 0; gi < groups.Count; gi++)
        {
            var group = groups[gi];
            if (group == null) continue;

            var chars = group.characters;
            var enes = group.enemys;
            if (chars == null || enes == null) continue;

            float bestCharMaxX = float.NegativeInfinity;
            float bestEnemyMinX = float.PositiveInfinity;

            // --- CHARACTERS ---
            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                if (c == null || c.currentState == CharacterState.Die || !c.gameObject.activeSelf) continue;

                // Nếu group hiện tại đã hết địch, gộp và thoát group này
                if (enes.Count == 0)
                {
                    MergeGroupToNearestEnemy(group);
                    break;
                }

                // RETARGET THÔNG MINH:
                if (c.target == null || c.target.currentState == CharacterState.Die || !c.target.gameObject.activeSelf)
                {
                    // 1) Ưu tiên enemy gần nhất trong group mình
                    var local = FindNearestInGroup(c, group);
                    // 2) Nếu group không còn địch khả dụng → tìm gần nhất toàn bản đồ
                    c.target = local ?? FindNearestAliveEnemyGlobal(c);

                    // Nếu vẫn null (không còn ai sống) thì bỏ qua
                    if (c.target == null) continue;
                }

                // Di chuyển / tấn công
                var attackPoint = GetAttackPointForCharacter(c.target, c); // giữ nguyên
                float dist = Vector2.Distance(c.transformParent.position, attackPoint.position);                                // CHANGED
                
                if (dist > c.distanceAttack)
                {
                    Vector3 dir = (attackPoint.position - c.transformParent.position).normalized;                               // CHANGED
                    c.Move(dir);
                }

                else
                {
                    c.Atack(c.target);
                    if (c.target != null && c.target.currentState == CharacterState.Die)
                    {
                        c.CanMove = true;
                        c.target = null; // ép retarget ở frame kế tiếp
                    }
                }

                // Cập nhật best char (max X)
                float cx = c.transformParent.position.x;
                if (cx > bestCharMaxX)
                {
                    bestCharMaxX = cx;
                    group.CharacterBest = c;
                }
            }

            // --- ENEMIES ---
            for (int j = 0; j < enes.Count; j++)
            {
                var e = enes[j];
                if (e == null) continue;

                e.UpdateEffect();

                if (e.currentState == CharacterState.Die || e.currentState == CharacterState.Hurt || !e.CanActive || !e.gameObject.activeSelf)
                    continue;

                // Nếu group hiện tại đã hết char, gộp và thoát group này
                if (chars.Count == 0)
                {
                    MergeGroupToNearestCharacter(group);
                    break;
                }

                // RETARGET THÔNG MINH:
                if (e.target == null || e.target.currentState == CharacterState.Die || !e.target.gameObject.activeSelf)
                {
                    var local = FindNearestInGroup(e, group);
                    e.target = local ?? FindNearestAliveCharacterGlobal(e);
                    if (e.target == null) continue;
                }

                var attackPoint = GetAttackPointForEnemy(e.target, e); // giữ nguyên
                float dist = Vector2.Distance(e.transformParent.position, attackPoint.position);    
                                           
                if (dist > e.distanceAttack)
                {
                    Vector3 dir = (attackPoint.position - e.transformParent.position).normalized;                               // CHANGED
                    e.Move(dir);
                }
                else
                {
                    e.Atack(e.target);
                    if (e.target != null && e.target.currentState == CharacterState.Die)
                    {
                        e.CanMove = true;
                        e.target = null;
                    }
                }

                // Cập nhật best enemy (min X)
                float ex = e.transformParent.position.x;
                if (ex < bestEnemyMinX)
                {
                    bestEnemyMinX = ex;
                    group.EnemyBest = e;
                }
            }
        }
    }
    #endregion
    // ======================================================
    // ====== HÀM GỘP NHÓM KHI ENEMY CHẾT HẾT ===============
    // ======================================================
    private void MergeGroupToNearestEnemy(Group deadGroup)
    {
        if (deadGroup == null || deadGroup.characters.Count == 0) return;
        if (deadGroup.CharacterBest == null) return;

        Vector2 charPos = deadGroup.CharacterBest.transformParent.position;
        Group nearestGroup = null;
        float minDist = float.MaxValue;

        // Tìm group có EnemyBest gần nhất
        foreach (var otherGroup in groups)
        {
            if (otherGroup == deadGroup) continue;
            if (otherGroup.enemys == null || otherGroup.enemys.Count == 0) continue;
            if (otherGroup.EnemyBest == null) continue;

            float dist = Vector2.Distance(charPos, otherGroup.EnemyBest.transformParent.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearestGroup = otherGroup;
            }
        }

        // Không có enemy nào còn sống → thôi
        if (nearestGroup == null) return;

        // Gộp toàn bộ Character sang group enemy gần nhất
        nearestGroup.characters.AddRange(deadGroup.characters);

        Debug.Log($"🟦 Gộp group {groups.IndexOf(deadGroup)} (enemy chết) → {groups.IndexOf(nearestGroup)} | Dist={minDist:F2}");

        groups.Remove(deadGroup);
    }

    // ======================================================
    // ====== HÀM GỘP NHÓM KHI CHARACTER CHẾT HẾT ===========
    // ======================================================
    private void MergeGroupToNearestCharacter(Group deadGroup)
    {
        if (deadGroup == null || deadGroup.enemys.Count == 0) return;
        if (deadGroup.EnemyBest == null) return;

        Vector2 enemyPos = deadGroup.EnemyBest.transformParent.position;
        Group nearestGroup = null;
        float minDist = float.MaxValue;

        // Tìm group có CharacterBest gần nhất
        foreach (var otherGroup in groups)
        {
            if (otherGroup == deadGroup) continue;
            if (otherGroup.characters == null || otherGroup.characters.Count == 0) continue;
            if (otherGroup.CharacterBest == null) continue;

            float dist = Vector2.Distance(enemyPos, otherGroup.CharacterBest.transformParent.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearestGroup = otherGroup;
            }
        }

        // Không còn group character nào sống
        if (nearestGroup == null) return;

        // Gộp toàn bộ Enemy sang group character gần nhất
        nearestGroup.enemys.AddRange(deadGroup.enemys);

        Debug.Log($"🟥 Gộp group {groups.IndexOf(deadGroup)} (char chết) → {groups.IndexOf(nearestGroup)} | Dist={minDist:F2}");

        groups.Remove(deadGroup);
    }

    private Transform GetAttackPointForCharacter(Enemy target, Character character)
    {
        if (target == null) return null;

        // 1) Vector từ Character -> Enemy
        Vector2 toEnemy = (character.transform.position - target.transform.position).normalized;

        // 2) Hướng nhìn (right) của Enemy (trong world space)
        Vector2 enemyRight = new Vector2(target.transform.localScale.x, 0);

        // 3) Dot: nếu >= 0 ⇒ cùng hướng (< 90°) ⇒ Character đang ở phía TRƯỚC enemy
        float dot = Vector2.Dot(enemyRight, toEnemy);

        // 4) Lật character dựa vào hướng right của enemy:
        // - Nếu enemyRight.x < 0 (đang nhìn sang trái) => GIỮ char scale X DƯƠNG (không lật)
        // - Nếu enemyRight.x > 0 (đang nhìn sang phải) => LẬT char scale X ÂM để đối diện
        Vector3 cScale = character.transform.localScale;
        if (enemyRight.x > 0f)
            cScale.x = Mathf.Abs(cScale.x);   // lật sang âm
        else
            cScale.x = -Mathf.Abs(cScale.x);   // giữ dương
        character.transform.localScale = cScale;

        if (character.transform.position.x > target.transform.position.x)
        {
            Vector3 scale = character.transform.localScale;
            scale.x = -Mathf.Abs(scale.x);
            character.transform.localScale = scale;
        }
        else
        {
            Vector3 scale = character.transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            character.transform.localScale = scale;
        }

        if (dot > 0)
        {
            return target.transformParent;
        }
        else
        {
            return target.transformParentBack;
        }
    }

    private Transform GetAttackPointForEnemy(Character target, Enemy enemy)
    {
        if (target == null) return null;

        // 1) Vector từ Enemy -> Character
        Vector2 toCharacter = (enemy.transform.position - target.transform.position).normalized;

        // 2) Hướng nhìn (right) của Character
        Vector2 charRight = new Vector2(target.transform.localScale.x, 0);

        // 3) Dot product: xác định Enemy đang ở trước hay sau Character
        float dot = Vector2.Dot(charRight, toCharacter);

        if (enemy.transform.position.x > target.transform.position.x)
        {
            Vector3 scale = enemy.transform.localScale;
            scale.x = -Mathf.Abs(scale.x);
            enemy.transform.localScale = scale;
        }
        else
        {
            Vector3 scale = enemy.transform.localScale;
            scale.x = Mathf.Abs(scale.x);
            enemy.transform.localScale = scale;
        }

        // 5) Trả về điểm tấn công tương ứng
        return (dot >= 0f) ? target.transformParent     // Enemy ở phía trước mặt Character
                           : target.transformParentBack; // Enemy ở phía sau lưng Character
    }
    // Loại null/Die/inactive khỏi group (KHÔNG remove CanActive/Hurt)
private static void PruneGroupInPlace(Group g)
{
    if (g == null) return;

    if (g.characters != null)
        g.characters.RemoveAll(c => c == null || !c.gameObject.activeInHierarchy || c.currentState == CharacterState.Die);

    if (g.enemys != null)
        g.enemys.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy || e.currentState == CharacterState.Die);
}

// Gộp tất cả unit còn "sống" vào pool (để tìm gần nhất toàn bản đồ)
private void RebuildAlivePools()
{
    _aliveCharsPool.Clear();
    _aliveEnesPool.Clear();

    foreach (var g in groups)
    {
        if (g == null) continue;
        if (g.characters != null) _aliveCharsPool.AddRange(g.characters);
        if (g.enemys != null)     _aliveEnesPool.AddRange(g.enemys);
    }
    GameUtils.CleanNullsInPlace(_aliveCharsPool);
    GameUtils.CleanNullsInPlace(_aliveEnesPool);
}

    // Tìm enemy sống gần nhất TOÀN BẢN ĐỒ cho nhân vật c
    private Enemy FindNearestAliveEnemyGlobal(Character c)
    {
        return FindNearest(_aliveEnesPool, c);
    }

    // Tìm character sống gần nhất TOÀN BẢN ĐỒ cho enemy e
    private Character FindNearestAliveCharacterGlobal(Enemy e)
    {
        return FindNearest(_aliveCharsPool, e);
    }

    // Tìm trong NỘI BỘ group (ưu tiên nội bộ trước toàn cục)
    private Enemy FindNearestInGroup(Character c, Group g)
    {
        if (g == null || g.enemys == null || g.enemys.Count == 0) return null;
        return FindNearest(g.enemys, c);
    }

    private Character FindNearestInGroup(Enemy e, Group g)
    {
        if (g == null || g.characters == null || g.characters.Count == 0) return null;
        return FindNearest(g.characters, e);
    }
    // Tìm ENEMY gần nhất cho 1 CHARACTER (dùng được cho List hoặc bất kỳ IList)
private Enemy FindNearest(IList<Enemy> candidates, Character c)
{
    if (c == null || candidates == null || candidates.Count == 0) return null;
    var cp = GetWorldPos(c);
    float best = float.PositiveInfinity;
    Enemy pick = null;

    for (int i = 0; i < candidates.Count; i++)
    {
        var e = candidates[i];
        if (e == null || !e.gameObject.activeInHierarchy || e.currentState == CharacterState.Die) continue;
        float d = Vector2.SqrMagnitude(GetWorldPos(e) - cp);
        if (d < best) { best = d; pick = e; }
    }
    return pick;
}

    // Tìm CHARACTER gần nhất cho 1 ENEMY
    private Character FindNearest(IList<Character> candidates, Enemy e)
    {
        if (e == null || candidates == null || candidates.Count == 0) return null;
        var ep = GetWorldPos(e);
        float best = float.PositiveInfinity;
        Character pick = null;

        for (int i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            if (c == null || !c.gameObject.activeInHierarchy || c.currentState == CharacterState.Die) continue;
            float d = Vector2.SqrMagnitude(GetWorldPos(c) - ep);
            if (d < best) { best = d; pick = c; }
        }
        return pick;
    }

    #endregion
    public enum TypeObject { Character, Enemy };
}