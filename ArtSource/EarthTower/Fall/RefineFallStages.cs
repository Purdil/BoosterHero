// Permanent art placement pass; keeps prefab GUIDs, platforms and gameplay data.
if(UnityEngine.Application.isPlaying)throw new System.Exception("Run in Edit Mode.");
var paths=new System.Collections.Generic.List<string>{"Assets/_Project/_Prefabs/EarthTower/Fall/Fall_EarthTower_Stage.prefab"};
paths.AddRange(UnityEditor.AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/_Prefabs/EarthTower/Fall/Stages50m"}).Select(UnityEditor.AssetDatabase.GUIDToAssetPath));
var reports=new System.Collections.Generic.List<object>();
UnityEngine.Bounds BoxBounds(UnityEngine.BoxCollider box){
    var b=new UnityEngine.Bounds(box.transform.TransformPoint(box.center),UnityEngine.Vector3.zero);
    for(int i=0;i<8;i++)b.Encapsulate(box.transform.TransformPoint(box.center+UnityEngine.Vector3.Scale(box.size*.5f,new UnityEngine.Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
    return b;
}
UnityEngine.Bounds TreeBounds(UnityEngine.Transform tree){
    var rs=tree.GetComponentsInChildren<UnityEngine.Renderer>();var b=rs[0].bounds;
    foreach(var r in rs)b.Encapsulate(r.bounds);return b;
}
foreach(var path in paths){
    var root=UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try{
        var platforms=root.transform.Find("Platforms").GetComponentsInChildren<UnityEngine.BoxCollider>();
        var boxes=platforms.Select(BoxBounds).ToArray();
        if(path.Contains("Stages50m")){
            var wall=root.transform.Find("WallTrees");
            var additions=new[]{
                new{name="Maple_Wall_Front_Fill",source="Maple_Wall_Front_Lower",height=24f},
                new{name="Maple_Wall_Back_Fill",source="Maple_Wall_Back_Lower",height=24.5f},
                new{name="Maple_Wall_Left_LowerFill",source="Maple_Wall_Left_Middle",height=7.5f},
                new{name="Maple_Wall_Right_UpperFill",source="Maple_Wall_Right_Middle",height=34f}
            };
            var prop=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/_Prefabs/EarthTower/Fall/Props/Fall_MapleTree.prefab");
            foreach(var addition in additions){
                if(wall.Find(addition.name))continue;
                var template=wall.Find(addition.source);
                var item=(UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prop,root.scene);
                item.name=addition.name;item.transform.SetParent(wall,false);
                var p=template.localPosition;p.y=addition.height;
                item.transform.localPosition=p;item.transform.localRotation=template.localRotation;item.transform.localScale=template.localScale;
            }
        }
        var trees=root.GetComponentsInChildren<UnityEngine.Transform>().Where(t=>t.name.StartsWith("Maple_")).ToArray();
        var changes=new System.Collections.Generic.List<object>();
        foreach(var tree in trees){
            var before=tree.localPosition;var bounds=TreeBounds(tree);
            if(tree.name.Contains("_Ledge_")){
                var parent=tree.parent;var support=parent.GetComponentsInChildren<UnityEngine.BoxCollider>().FirstOrDefault();
                if(!support)support=platforms.OrderBy(p=>(BoxBounds(p).center-bounds.center).sqrMagnitude).First();
                float dy=BoxBounds(support).max.y+.10f-bounds.min.y;
                tree.position+=UnityEngine.Vector3.up*dy;
            }else{
                // Whole renderer bounds with a margin: even foliage clears ledges.
                bool Clear(UnityEngine.Bounds b){b.Expand(new UnityEngine.Vector3(.16f,.24f,.16f));return !boxes.Any(p=>p.Intersects(b));}
                if(!Clear(bounds)){
                    bool found=false;var origin=tree.position;
                    for(int step=1;step<=80&&!found;step++)foreach(var sign in new[]{-1,1}){
                        float dy=step*.05f*sign;var candidate=bounds;candidate.center+=UnityEngine.Vector3.up*dy;
                        if(candidate.min.y<.5f||candidate.max.y>(path.Contains("Stages50m")?47.5f:28f)||!Clear(candidate))continue;
                        tree.position=origin+UnityEngine.Vector3.up*dy;found=true;break;
                    }
                    if(!found)throw new System.Exception("No clear placement for "+tree.name+" in "+path);
                }
            }
            changes.Add(new{tree=tree.name,offset=(tree.localPosition-before).ToString("F3")});
        }
        int crownOverlaps=0;
        if(path.Contains("Stages50m")){
            // Stagger all faces through the height range. Also check projected
            // crown bounds so trees on adjacent walls do not appear glued together.
            var targets=new[]{
                new{name="Maple_Wall_Left_LowerFill",height=5f},
                new{name="Maple_Wall_Back_Lower",height=9f},
                new{name="Maple_Wall_Front_Lower",height=13f},
                new{name="Maple_Wall_Right_Middle",height=17f},
                new{name="Maple_Wall_Left_Middle",height=21f},
                new{name="Maple_Wall_Back_Fill",height=25f},
                new{name="Maple_Wall_Front_Fill",height=29f},
                new{name="Maple_Wall_Right_UpperFill",height=33f},
                new{name="Maple_Wall_Back_Upper",height=37f},
                new{name="Maple_Wall_Front_Upper",height=41f}
            };
            UnityEngine.Rect Crown(UnityEngine.Bounds b){
                var min=b.min;min.y=b.max.y-b.size.y*.55f;b.SetMinMax(min,b.max);
                var right=new UnityEngine.Vector3(.804f,0,.594f);var up=new UnityEngine.Vector3(-.132f,.975f,.179f);
                var low=new UnityEngine.Vector2(float.MaxValue,float.MaxValue);var high=-low;
                for(int i=0;i<8;i++){
                    var p=b.center+UnityEngine.Vector3.Scale(b.extents,new UnityEngine.Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var q=new UnityEngine.Vector2(UnityEngine.Vector3.Dot(p,right),UnityEngine.Vector3.Dot(p,up));low=UnityEngine.Vector2.Min(low,q);high=UnityEngine.Vector2.Max(high,q);
                }
                return UnityEngine.Rect.MinMaxRect(low.x-.12f,low.y-.18f,high.x+.12f,high.y+.18f);
            }
            var crowns=trees.Where(t=>t.name.Contains("_Ledge_")).Select(t=>Crown(TreeBounds(t))).ToList();
            foreach(var target in targets){
                var tree=trees.First(t=>t.name==target.name);var original=tree.position;var bounds=TreeBounds(tree);bool found=false;
                for(int step=0;step<=120&&!found;step++)foreach(var sign in new[]{1,-1}){
                    float y=target.height+step*.05f*sign;var candidate=bounds;candidate.center+=UnityEngine.Vector3.up*(y-original.y);
                    if(candidate.min.y<.5f||candidate.max.y>47.5f)continue;
                    var padded=candidate;padded.Expand(new UnityEngine.Vector3(.16f,.24f,.16f));
                    if(boxes.Any(b=>b.Intersects(padded)))continue;
                    var crown=Crown(candidate);if(crowns.Any(r=>r.Overlaps(crown)))continue;
                    tree.position=new UnityEngine.Vector3(original.x,y,original.z);crowns.Add(crown);found=true;break;
                }
                if(!found)throw new System.Exception("No evenly spaced position for "+tree.name+" in "+path);
            }
            for(int a=0;a<crowns.Count;a++)for(int b=a+1;b<crowns.Count;b++)if(crowns[a].Overlaps(crowns[b]))crownOverlaps++;
        }
        int intersections=trees.Sum(t=>boxes.Count(b=>TreeBounds(t).Intersects(b)));
        if(intersections!=0)throw new System.Exception("Tree/ledge overlap remains in "+path+": "+intersections);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,path);
        reports.Add(new{prefab=path,trees=trees.Length,platforms=boxes.Length,treePlatformBoundsIntersections=intersections,projectedCrownOverlaps=crownOverlaps,changes});
    }finally{UnityEditor.PrefabUtility.UnloadPrefabContents(root);}
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText("ArtSource/EarthTower/Fall/FallPlacement_Validation.json",Newtonsoft.Json.JsonConvert.SerializeObject(reports,Newtonsoft.Json.Formatting.Indented));
return reports;
