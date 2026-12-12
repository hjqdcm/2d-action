# 宗门广场 NPC 场景图 v1

使用内置 ImageGen 为 20 位事件 NPC 各生成一张透明底站姿图。生成统一使用下面的提示词，每张图的第一张参考图是对应 NPC 的 `SectNPCs/*-v1.png` 对话立绘，第二张参考图是宗门广场实机截图中的主角局部。场景图位于 `Assets/SlashDemo/Resources/SlashDemo/SectNPCs/World`，沿用原角色文件名。

## 生成提示词

> Create ONE original game-ready standing overworld sprite of the exact existing wuxia NPC shown in Reference 1. Reference 1 supplies this character's identity, age, hair, robe layers, colors and held props. Reference 2 is ONLY a camera angle, projected body proportion, and game-render style reference, from the Unity game itself. Faithfully redraw the NPC from scratch at the camera in Reference 2, standing at ease and facing down-left on-screen (front-left three-quarter). Orthographic action RPG camera pitched down around 45 degrees from horizontal. Camera is visibly ABOVE the crown. See the top of the hair and top of both shoulders, the upper slopes of sleeves, and tops of the shoes. Torso and especially legs are foreshortened by this real camera angle. Compact grounded hero-like adult proportions, moderately broad shoulders and substantial layered fabric, visible foot placement and a stance width like the game hero, projected silhouette approximately 4.5 to 5 heads high, no elongated runway legs, no chibi. Match the rich painterly readable game-sprite forms with crisp light and shade and muted xianxia costume colors. Keep the NPC's reference props practical and close to the body, with any long prop topping out below the head, both shoes fully visible. Output a single centered full-body character crop with margins on all sides, transparent RGBA background, no backdrop, floor, shadow, UI, text, effects, border, pedestal, second character, or extra pose.

## 场景导入

Unity 导入时以可见身体高度设置每单位像素数，脚底设为精灵锚点。场景中按与主角共用的角色缩放参数等比设置大小。
