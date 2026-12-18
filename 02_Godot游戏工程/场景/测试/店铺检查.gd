extends Node
## 店铺页结构检查：状态切换、透明交互区、人物未接入、暂停。

var _失败 := 0


func _检查(条件: bool, 说明: String) -> void:
	if 条件:
		print("PASS  ", 说明)
	else:
		_失败 += 1
		print("FAIL  ", 说明)


func _真实点击(场景: Node, 位置: Vector2) -> void:
	_鼠标键(场景, 位置, true)
	_鼠标键(场景, 位置, false)


func _鼠标键(场景: Node, 位置: Vector2, 按下: bool) -> void:
	var 键 := InputEventMouseButton.new()
	键.button_index = MOUSE_BUTTON_LEFT
	键.pressed = 按下
	键.position = 位置
	键.global_position = 位置
	场景.get_viewport().push_input(键, true)


func _鼠标移(场景: Node, 位置: Vector2) -> void:
	var 移 := InputEventMouseMotion.new()
	移.position = 位置
	移.global_position = 位置
	场景.get_viewport().push_input(移, true)


func _ready() -> void:
	var 场景 := preload("res://场景/玩法/店铺.tscn").instantiate()
	add_child(场景)
	await get_tree().process_frame
	_检查(场景.行动耗时分钟 == 15, "每次有效行动默认推进 15 分钟")
	场景.行动耗时分钟 = 0  # 布局检查不推进时间，实际耗时由时间自测覆盖。

	var 客人框: Control = 场景.get_node("客人框")
	var 立绘: TextureRect = 场景.get_node("客人框/立绘")
	var 装饰层: Control = 场景.get_node("装饰层")
	var 需求气泡: Panel = 场景.get_node("需求气泡")
	var 门点击: Button = 场景.get_node("门点击")
	var 暂停遮罩: Control = 场景.get_node("暂停遮罩")

	_检查(场景.get_node_or_null("提示") == null, "底部署名提示已移除")
	_检查(客人框.size == Vector2(192, 320), "客人框为完整 192×320")
	_检查(not 客人框.clip_contents, "客人框没有裁剪立绘")
	_检查(立绘.size == Vector2(192, 320), "立绘画布完整 192×320")
	_检查(装饰层.visible, "初始营业状态为闭门")
	_检查(not 需求气泡.visible, "闭门时需求气泡隐藏")
	_检查(not 门点击.disabled, "闭门时门可点击")
	_检查(not 场景.外出箭头.visible and 场景.外出点击.disabled, "未到收摊时间时外出箭头隐藏")
	_检查(场景.外出箭头.texture.get_size() == Vector2(24, 14) and 场景.外出箭头.position == Vector2(297, 200), "外出箭头按 Godot 位置原尺寸显示")
	_检查(not 场景.店外页面.visible and not 场景.睡觉面板.visible, "店外与睡觉面板初始隐藏")
	var 睡觉点击: Button = 场景.get_node("睡觉点击")
	_检查(睡觉点击.position.x == 0.0 and is_equal_approx(睡觉点击.position.y, 267.5658) and is_equal_approx(睡觉点击.size.x, 124.0) and is_equal_approx(睡觉点击.size.y, 84.8684), "睡觉点击区按红色概念范围，不显示红色素材")
	_检查(场景.get_node_or_null("图层4") == null, "红色概念覆盖图没有放进正式场景")

	for 路径 in ["装饰层/左装饰", "装饰层/左家具", "装饰层/右装饰", "装饰层/右家具", "箱子",
			"柜台UI/交易区", "柜台UI/道具区", "柜台UI/自己道具", "柜台UI/特殊1", "柜台UI/特殊2"]:
		var 面板: Panel = 场景.get_node(路径)
		_检查(面板.get_theme_stylebox("panel") is StyleBoxEmpty, "%s 无可见底板" % 路径)
		_检查(面板.get_child_count() == 1, "%s 只剩点击区" % 路径)

	var 桌子: TextureRect = 场景.get_node("桌子_最上层")
	var 拉手: Button = 场景.get_node("拉手")
	var 背包面板: TextureRect = 场景.get_node("背包面板")
	var 背包收起: Button = 场景.get_node("背包收起")
	_检查(桌子.texture.get_size() == Vector2(640, 168), "桌子已换成 640×168 最新素材")
	_检查(桌子.position.y == 192 and 桌子.size.y == 168, "桌子底边对齐画面底部")
	var 合成按钮: Button = 场景.get_node("合成点击")
	_检查(合成按钮.position == Vector2(394, 279) and 合成按钮.size == Vector2(19, 18), "合成点击区对准最新桌子圆形按钮")
	_检查(合成按钮.z_index > 桌子.z_index, "合成点击区位于桌子素材上方")

	var 箱: TextureRect = 场景.get_node("家具_箱子")
	var 架: TextureRect = 场景.get_node("家具_架子")
	_检查(箱.texture.get_size() == Vector2(93, 62) and 架.texture.get_size() == Vector2(88, 89), "箱子架子按素材原尺寸")
	_检查(is_equal_approx(箱.position.y + 箱.size.y, 227.0) and is_equal_approx(架.position.y + 架.size.y, 209.0), "箱子架子底边按 Godot 内摆放（箱227 架209）")
	_检查(箱.position.x == 18.0 and 架.position.x == 455.0, "箱子架子水平按 Godot 内摆放（箱18 架455）")
	_检查(桌子.z_index > 箱.z_index and 桌子.z_index > 架.z_index, "桌子层级高于箱子架子")
	场景.摆出家具("箱子", false)
	_检查(not 箱.visible, "未做出时家具可隐藏")
	场景.摆出家具("箱子", true)
	_检查(箱.visible, "做出后箱子摆出来")

	var 道具物件: Node2D = 场景.get_node_or_null("背包面板/道具堆/物件")
	_检查(道具物件 == null or 道具物件.get_child_count() == 0, "背包里不再放道具物体")
	_检查(场景.get_node_or_null("背包面板/道具列表") == null, "背包里不显示名字和数量")

	_检查(not 背包面板.visible and not 背包收起.visible, "背包初始收起")
	_真实点击(场景, Vector2(270, 352))
	_检查(背包面板.visible, "真实点击拉手能打开背包")
	if 背包面板.visible and 场景._背包补间:
		_检查(is_equal_approx(背包面板.position.y, 350.0), "拉出起点正好盖住向上按钮")
		var 开补间: Tween = 场景._背包补间
		if 开补间.is_running():
			await 开补间.finished
		_检查(is_equal_approx(背包面板.position.y, 268.0) and is_equal_approx(背包面板.position.y + 背包面板.size.y, 360.0), "背包底边和场景底部对齐")
		_检查(is_equal_approx(背包面板.position.x + 122.0, 拉手.position.x + 拉手.size.x / 2.0), "背包和桌子上按钮同一条竖线，不在屏幕正中")
		_检查(is_equal_approx(背包收起.position.y, 264.0), "收起按钮跟着背包顶部箭头")
		_检查(背包面板.get_global_rect().grow(0.5).encloses(Rect2(拉手.global_position, 拉手.size)), "背包拉出后向上箭头被遮住")
		_真实点击(场景, Vector2(270, 273))
		_检查(背包面板.visible and 背包面板.position.y < 286.0, "点向下箭头后先向下滑回")
		var 收补间: Tween = 场景._背包补间
		if 收补间 and 收补间.is_running():
			await 收补间.finished
		_检查(not 背包面板.visible and not 背包收起.visible, "滑回后背包收起")
		_检查(拉手.visible, "收起后桌子拉手重新露出来")
	else:
		_检查(false, "拉出从下方滑出，不是瞬间到位")

	# 背包拖拽与格子高光
	场景.get_node("拉手").pressed.emit()
	await 场景._背包补间.finished
	var 道具A: ColorRect = 场景._测试道具容器.get_child(0)
	var 道具B: ColorRect = 场景._测试道具容器.get_child(1)
	_检查(道具A.size == Vector2(40, 20) and 道具B.size == Vector2(20, 40), "测试道具横 2 格、竖 2 格")
	_检查(场景._高光容器.get_child_count() == 0, "平时不显示格子高光")
	_鼠标键(场景, Vector2(180, 222), true)
	_检查(场景._拖拽道具 == 道具A, "按住道具开始拖拽")
	_鼠标移(场景, Vector2(270, 320))
	_检查(场景._高光容器.get_child_count() == 2, "横着两格就亮两格")
	if 场景._高光容器.get_child_count() == 2:
		var 亮格: ColorRect = 场景._高光容器.get_child(0)
		_检查(亮格.color.r > 0.95 and 亮格.color.g > 0.95 and 亮格.color.b > 0.95, "高光是亮白色")
	_鼠标键(场景, Vector2(270, 320), false)
	_检查(道具A.get_parent() == 场景._已放容器, "松手后道具放进背包")
	_检查(场景._高光容器.get_child_count() == 0, "放入后高光消失")
	var 相对: Vector2 = 道具A.position - 场景.网格原点
	_检查(is_zero_approx(fmod(相对.x, 20.0)) and is_zero_approx(fmod(相对.y, 20.0)), "放入后吸附到 20 网格")
	_鼠标键(场景, Vector2(230, 228), true)
	_鼠标移(场景, Vector2(300, 320))
	var 竖向 := false
	if 场景._高光容器.get_child_count() == 2:
		var 格0: ColorRect = 场景._高光容器.get_child(0)
		var 格1: ColorRect = 场景._高光容器.get_child(1)
		竖向 = is_equal_approx(格0.position.x, 格1.position.x) and is_equal_approx(absf(格0.position.y - 格1.position.y), 20.0)
	_检查(竖向, "竖着两格就竖着亮两格")
	_鼠标键(场景, Vector2(300, 320), false)
	var 原位置: Vector2 = 道具B.position
	_鼠标键(场景, 场景.背包面板.position + 原位置 + 道具B.size / 2.0, true)
	_鼠标移(场景, Vector2(100, 100))
	_检查(场景._高光容器.get_child_count() == 0, "背包外没有高光")
	_鼠标键(场景, Vector2(100, 100), false)
	_检查(道具B.get_parent() == 场景._已放容器 and 道具B.position == 原位置, "背包外松手回到原位置")
	场景.get_node("背包收起").pressed.emit()
	await 场景._背包补间.finished

	# 抽屉：按概念图逐格抄坐标；两个独立格，只收标注道具，一格一件。
	_检查(场景._抽屉格.size() == 2, "抽屉有两个独立放置位")
	_检查(场景._抽屉格[0].position == Vector2(456, 324) and 场景._抽屉格[1].position == Vector2(576, 324), "抽屉位置与 Godot 概念图一致")
	道具A.reparent(场景._测试道具容器, false)
	道具A.position = Vector2(160, 212)
	道具A.size = Vector2(40, 20)
	道具B.reparent(场景._测试道具容器, false)
	道具B.position = Vector2(220, 208)
	道具B.size = Vector2(20, 40)
	道具A.set_meta("allow_item2", false)
	_鼠标键(场景, Vector2(180, 222), true)
	_鼠标移(场景, Vector2(473, 328))
	_检查(not 场景._拖拽可放, "未标注道具不能放进抽屉")
	_鼠标键(场景, Vector2(473, 328), false)
	_检查(道具A.get_parent() == 场景._测试道具容器 and 道具A.position == Vector2(160, 212), "抽屉拒绝后道具原路返回")
	道具A.set_meta("allow_item2", true)
	_鼠标键(场景, Vector2(180, 222), true)
	_鼠标移(场景, Vector2(473, 328))
	_检查(场景._拖拽可放 and 场景._拖拽抽屉格 == 0, "标注道具进入抽屉格即可生效")
	_检查(场景._抽屉高光容器.get_child_count() == 1, "抽屉不看宽高，只提示一个位置")
	_鼠标键(场景, Vector2(473, 328), false)
	_检查(道具A.get_parent() == 场景._抽屉格[0], "宽道具也能放入抽屉")
	_检查(is_equal_approx(道具A.position.y + 道具A.size.y, 场景.抽屉格尺寸.y), "抽屉道具底边对齐格子底边")
	_鼠标键(场景, Vector2(230, 228), true)
	_鼠标移(场景, Vector2(473, 328))
	_检查(not 场景._拖拽可放, "抽屉已有道具时不能放新道具")
	_鼠标键(场景, Vector2(473, 328), false)
	_检查(道具B.get_parent() == 场景._测试道具容器 and 道具B.position == Vector2(220, 208), "抽屉占用时新道具原路返回")
	_鼠标键(场景, Vector2(230, 228), true)
	_鼠标移(场景, Vector2(593, 328))
	_检查(场景._拖拽可放 and 场景._拖拽抽屉格 == 1, "另一个抽屉格独立生效")
	_鼠标键(场景, Vector2(593, 328), false)
	_检查(道具B.get_parent() == 场景._抽屉格[1] and is_equal_approx(道具B.position.y + 道具B.size.y, 场景.抽屉格尺寸.y), "第二格独立放置且底边对齐")

	# 道具2：高度不占格，宽度决定占列；左排独立，前排遮挡并优先拖拽。
	_检查(场景._道具2格.size() == 16, "道具2左右两组共 16 格")
	_检查(场景._道具2格[0].position == Vector2(461, 219) and 场景._道具2格[8].position == Vector2(441, 241), "道具2左组位置与概念图一致")
	_检查(场景._道具2格[4].position == Vector2(555, 220) and 场景._道具2格[12].position == Vector2(555, 240), "道具2右组无间隔且位置一致")
	_检查(场景._道具2格[8].z_index > 场景._道具2格[0].z_index and 场景._道具2格[12].z_index > 场景._道具2格[4].z_index, "道具2前排始终遮挡后排")
	道具A.reparent(场景._测试道具容器, false)
	道具A.position = Vector2(160, 212)
	道具B.reparent(场景._测试道具容器, false)
	道具B.position = Vector2(220, 208)
	道具B.size = Vector2(20, 60)
	道具A.set_meta("allow_item2", false)
	_鼠标键(场景, Vector2(180, 222), true)
	_鼠标移(场景, Vector2(461, 250))
	_检查(not 场景._拖拽可放, "未标注道具不能放入道具2")
	_鼠标键(场景, Vector2(461, 250), false)
	_检查(道具A.get_parent() == 场景._测试道具容器, "道具2拒绝后返回原位置")
	道具A.set_meta("allow_item2", true)
	_鼠标键(场景, Vector2(230, 228), true)
	_鼠标移(场景, Vector2(471, 230))
	_检查(场景._拖拽可放 and 场景._拖拽目标格.size() == 1 and 场景._拖拽目标格[0] == 9, "高三格宽一格只占底部一格")
	_检查(场景._道具2高光容器.get_child_count() == 1, "高道具只高亮一个道具2格子")
	_鼠标键(场景, Vector2(471, 230), false)
	_检查(道具B.get_parent() == 场景._道具2格[9] and 场景._道具2占用[9] == 道具B and 场景._道具2占用.size() == 1, "左道具区所有高道具只占底边所在格，不多占上排")
	_检查(is_equal_approx(道具B.position.y + 道具B.size.y, 20.0), "道具2高道具底边对齐")
	_鼠标键(场景, Vector2(180, 222), true)
	_鼠标移(场景, Vector2(481, 228))
	_检查(场景._拖拽可放 and 场景._拖拽目标格.size() == 2, "宽两格就占两列")
	_检查(场景._道具2高光容器.get_child_count() == 2, "宽两格高亮两列")
	_鼠标键(场景, Vector2(481, 228), false)
	_检查(道具A.get_parent() == 场景._道具2格[0] and 场景._道具2占用[0] == 道具A and 场景._道具2占用[1] == 道具A, "上排仍可独立放置且宽道具占两列")
	_检查(is_equal_approx(道具A.position.y + 道具A.size.y, 20.0), "道具2宽道具底边对齐")
	_鼠标键(场景, Vector2(471, 231), true)
	_检查(场景._拖拽道具 == 道具B, "前后排重叠时优先拖出前排道具")
	_鼠标移(场景, Vector2(471, 208))
	_检查(not 场景._拖拽可放, "宽道具占用的列不能重复放入")
	_鼠标键(场景, Vector2(471, 208), false)
	_检查(道具B.get_parent() == 场景._道具2格[9] and 场景._道具2占用[9] == 道具B, "放置失败后原占格恢复")
	_鼠标键(场景, Vector2(471, 231), true)
	_鼠标移(场景, Vector2(565, 229))
	_检查(场景._拖拽可放 and 场景._拖拽目标格.size() == 2 and 场景._拖拽目标格[0] == 12 and 场景._拖拽目标格.has(4), "右组高道具同时占用实际覆盖的两排")
	_鼠标键(场景, Vector2(565, 229), false)
	_检查(道具B.get_parent() == 场景._道具2格[12] and 场景._道具2占用[12] == 道具B and 场景._道具2占用[4] == 道具B, "右组覆盖位置都被占用且底边对齐")
	_鼠标键(场景, Vector2(481, 229), true)
	_鼠标移(场景, Vector2(575, 229))
	_检查(not 场景._拖拽可放, "右组已覆盖的格子不能与别的道具重叠")
	_鼠标键(场景, Vector2(575, 229), false)
	_检查(道具A.get_parent() == 场景._道具2格[0] and 场景._道具2占用[0] == 道具A and 场景._道具2占用[1] == 道具A, "右组重叠被拒后原道具与占格不变")

	# 交易区：12 列两排，宽三格占三列，高三格只占底部所在排。
	_检查(场景._交易格.size() == 24, "交易区为 12 列乘两排")
	_检查(场景._交易格[0].position == Vector2(155, 217) and 场景._交易格[12].position == Vector2(134, 239), "交易区两排位置与概念图一致")
	_检查(场景._交易格[12].z_index > 场景._交易格[0].z_index, "交易区前排遮挡后排")
	场景._道具2占用.clear()
	道具A.reparent(场景._测试道具容器, false)
	道具A.position = Vector2(160, 212)
	道具A.size = Vector2(60, 60)
	道具B.reparent(场景._测试道具容器, false)
	道具B.position = Vector2(260, 208)
	道具B.size = Vector2(20, 60)
	_鼠标键(场景, Vector2(190, 242), true)
	_鼠标移(场景, Vector2(164, 228))
	_检查(场景._拖拽可放 and 场景._拖拽目标格.size() == 3, "交易区宽三格占三列")
	_检查(场景._交易高光容器.get_child_count() == 3, "交易区宽三格只高亮三列")
	_鼠标键(场景, Vector2(164, 228), false)
	_检查(道具A.get_parent() == 场景._交易格[12] and 场景._交易占用[12] == 道具A and 场景._交易占用[14] == 道具A, "宽三格高三格只占下排三列")
	_检查(is_equal_approx(道具A.position.y + 道具A.size.y, 20.0), "交易区三格高道具底边对齐")
	_鼠标键(场景, Vector2(270, 238), true)
	_鼠标移(场景, Vector2(165, 206))
	_检查(场景._拖拽可放 and 场景._拖拽目标格.size() == 1, "下排高道具不影响交易区上排")
	_鼠标键(场景, Vector2(165, 206), false)
	_检查(道具B.get_parent() == 场景._交易格[0] and 场景._交易占用[0] == 道具B, "上排独立放入宽一格高三格道具")
	_鼠标键(场景, Vector2(165, 225), true)
	_检查(场景._拖拽道具 == 道具A, "交易区重叠时优先拿到前排")
	_鼠标移(场景, Vector2(320, 120))
	_鼠标键(场景, Vector2(320, 120), false)
	_检查(道具A.get_parent() == 场景._交易格[12] and 场景._交易占用[12] == 道具A and 场景._交易占用[14] == 道具A, "取消拖拽后交易区原占格完整恢复")

	# 箱子背包：点箱子打开，叉关闭，20 网格，右上禁用格不可放。
	_检查(not 场景.箱子背包面板.visible, "箱子背包初始关闭")
	_真实点击(场景, Vector2(60, 180))
	_检查(场景.箱子背包面板.visible, "真实点击箱子打开背包")
	_检查(场景.箱子背包面板.texture.get_size() == Vector2(344, 264) and 场景.箱子背包面板.position == Vector2(148, 0), "箱子背包使用原图并居中显示")
	_真实点击(场景, Vector2(470, 22))
	_检查(not 场景.箱子背包面板.visible, "真实点击右上角叉关闭背包")
	_真实点击(场景, Vector2(60, 180))
	场景._交易占用.clear()
	场景._道具2占用.clear()
	道具A.reparent(场景._测试道具容器, false)
	道具A.position = Vector2(160, 212)
	道具A.size = Vector2(40, 20)
	道具B.reparent(场景._测试道具容器, false)
	道具B.position = Vector2(220, 208)
	道具B.size = Vector2(20, 40)
	_鼠标键(场景, Vector2(180, 222), true)
	_鼠标移(场景, Vector2(160, 34))
	_检查(场景._拖拽可放 and 场景._拖拽箱子格 == Vector2i(0, 0), "箱子背包有效格可以放入")
	_检查(场景._箱子高光容器.get_child_count() == 2, "箱子背包按 20 网格提示实际占格")
	_鼠标键(场景, Vector2(160, 34), false)
	_检查(道具A.get_parent() == 场景._箱子已放容器 and 道具A.position == Vector2(2, 24), "道具放入后吸附箱子网格")
	_鼠标键(场景, Vector2(230, 228), true)
	_鼠标移(场景, Vector2(460, 34))
	_检查(not 场景._拖拽可放 and 场景._箱子高光容器.get_child_count() == 0, "右上被挡格永久不可使用")
	_鼠标键(场景, Vector2(460, 34), false)
	_检查(道具B.get_parent() == 场景._测试道具容器 and 道具B.position == Vector2(220, 208), "放入右上禁用格失败后原路返回")
	_真实点击(场景, Vector2(470, 22))
	_检查(not 场景.箱子背包面板.visible, "背包内有道具时叉仍能关闭")
	_真实点击(场景, Vector2(60, 180))
	_检查(道具A.get_parent() == 场景._箱子已放容器, "重新打开后箱内道具保留")
	场景._关闭箱子背包()

	# 合成页：仅桌子按钮切换、共用箱子背包、材料工具拖放、成品拒绝手放、返回映射。
	var 合成 = 场景.合成页面
	var 合成美术 = 合成.get_node("合成美术")
	道具B.reparent(场景._已放容器, false)
	道具B.position = 场景.网格原点
	道具B.size = Vector2(20, 40)
	_检查(场景.get_node_or_null("架子点击") == null, "架子旧合成入口已移除")
	_真实点击(场景, Vector2(500, 160))
	await get_tree().process_frame
	_检查(not 合成.visible, "点击架子不会进入合成界面")
	_真实点击(场景, Vector2(403, 288))
	_检查(合成.visible, "只有桌子上的合成按钮能切换到合成页")
	_检查(合成美术.get_node("箱子").global_position == Vector2(163, 122) and 合成美术.get_node("背包").global_position == Vector2(122, 319), "合成页箱子背包位置照抄 Godot 场景")
	_检查(合成美术.get_node("材料").global_position == Vector2(518, 61) and 合成美术.get_node("成品").global_position == Vector2(518, 203) and 合成美术.get_node("工具").global_position == Vector2(370, 130), "材料成品工具位置照抄 Godot 场景")
	_检查(not 合成美术.get_node("材料").visible and not 合成美术.get_node("成品").visible and not 合成美术.get_node("工具").visible, "红蓝概念格不直接显示")
	_检查(合成.get_node("返回").is_visible_in_tree(), "返回按钮只在合成页显示")
	_检查(not 合成._可视层.visible, "可视关闭时合成页不显示区域文字")
	var 可见虚线数 := 0
	for 节点 in 合成.get_children():
		if 节点 is Line2D and 节点.is_visible_in_tree():
			可见虚线数 += 1
	_检查(可见虚线数 > 0, "可视关闭时材料框和成品框仍然显示")
	var 工具虚线数 := 0
	var 工具框隐藏 := true
	for 节点 in 合成._可视层.get_children():
		if 节点 is Line2D:
			工具虚线数 += 1
			if 节点.is_visible_in_tree():
				工具框隐藏 = false
	_检查(工具虚线数 > 0 and 工具框隐藏, "可视关闭时工具框与工具文字一起隐藏")
	var 返回文字: Label = 合成.get_node("返回/文字")
	_检查(返回文字.get_rect() == Rect2(15, 10, 41, 41) and 返回文字.horizontal_alignment == HORIZONTAL_ALIGNMENT_CENTER and 返回文字.vertical_alignment == VERTICAL_ALIGNMENT_CENTER, "返回文字在六边形按钮主体正中")
	_检查(not 合成美术.get_node("文字区域").visible, "绿色预测底框不显示")
	_检查(合成.文字.get_rect() == Rect2(422, 282, 192, 34) and 合成.文字.horizontal_alignment == HORIZONTAL_ALIGNMENT_CENTER and 合成.文字.vertical_alignment == VERTICAL_ALIGNMENT_CENTER, "概率文字在下方预测范围正中")
	_检查(合成.文字.text.is_empty(), "未放材料或工具时预测区为空")
	场景._切换可视(true)
	_检查(合成._可视层.visible and 工具虚线数 > 0, "可视开启后显示工具框和区域文字")
	var 区域框 := {"材料": 合成.材料框, "成品": 合成.成品框, "工具": 合成.工具框}
	for 名字 in 区域框:
		var 区域文字: Label = 合成._可视层.get_node(名字 + "文字")
		_检查(区域文字.get_rect() == 区域框[名字] and 区域文字.horizontal_alignment == HORIZONTAL_ALIGNMENT_CENTER and 区域文字.vertical_alignment == VERTICAL_ALIGNMENT_CENTER, "%s 文字位于各自框正中间" % 名字)
	场景._切换可视(false)
	_检查(not 合成._可视层.visible and 可见虚线数 > 0, "再次关闭可视后隐藏工具框与文字，材料成品框保留")
	_检查(道具A.get_parent() == 合成._箱子物品 and 道具A.position == Vector2(2, 24), "箱子内容共用同一实际道具节点")
	_检查(道具B.get_parent() == 合成._背包物品 and 道具B.position == Vector2(2, 279), "主背包内容映射到合成页背包")
	_鼠标键(场景, Vector2(22, 34), true)
	_鼠标移(场景, Vector2(438, 20))
	_检查(合成._拖拽可放 and 合成._拖拽目标区域 == "材料" and 合成._拖拽目标格.size() == 2, "材料区按宽度占两列")
	_检查(合成.文字.text.is_empty(), "拖到材料区时不再显示操作说明")
	_鼠标键(场景, Vector2(438, 20), false)
	_检查(道具A.get_parent() == 合成._材料格[0] and 合成._材料占用[0] == 道具A and 合成._材料占用[1] == 道具A, "材料放入后吸附并记录占格")
	_检查("合成概率：--" in 合成.文字.text and "产出品质：--" in 合成.文字.text, "放入材料后说明切换为概率预测")
	_检查(is_equal_approx(道具A.position.y + 道具A.size.y, 20.0), "材料底边对齐格子底边")
	_鼠标键(场景, Vector2(12, 299), true)
	_鼠标移(场景, Vector2(350, 79))
	_检查(合成._拖拽可放 and 合成._拖拽目标区域 == "工具", "背包中的工具可拖入工具区")
	_鼠标键(场景, Vector2(350, 79), false)
	_检查(道具B.get_parent() == 合成._工具格[3] and is_equal_approx(道具B.position.y + 道具B.size.y, 20.0), "工具独立吸附且高度不占额外排")
	_检查(道具B.global_position.y >= 合成.工具框.position.y + 1.0 and 道具B.global_position.y + 道具B.size.y <= 合成.工具框.end.y - 1.0, "工具完整位于工具框内部")
	_检查("合成概率：--" in 合成.文字.text and "产出品质：--" in 合成.文字.text and not "工具区" in 合成.文字.text, "放入工具后仍只显示概率预测")
	_鼠标键(场景, Vector2(438, 21), true)
	_鼠标移(场景, Vector2(438, 162))
	_检查(not 合成._拖拽可放, "成品区不接受手动放入")
	_鼠标键(场景, Vector2(438, 162), false)
	_检查(道具A.get_parent() == 合成._材料格[0] and 合成._材料占用[0] == 道具A, "成品拒绝后材料与原占格保留")
	_真实点击(场景, Vector2(381, 302))
	_检查(not 合成.visible, "点击返回切回主界面")
	_检查(道具A.get_parent() == 合成._材料格[0] and 道具B.get_parent() == 合成._工具格[3], "材料工具在合成页关闭后保留")
	_真实点击(场景, Vector2(403, 288))
	_鼠标键(场景, Vector2(438, 21), true)
	_鼠标移(场景, Vector2(22, 34))
	_检查(合成._拖拽可放 and 合成._拖拽目标区域 == "箱子", "材料可拖回共用箱子")
	_鼠标键(场景, Vector2(22, 34), false)
	_真实点击(场景, Vector2(381, 302))
	_检查(道具A.get_parent() == 场景._箱子已放容器 and 道具A.position == Vector2(2, 24), "返回主界面后箱子道具回到原容器")
	_真实点击(场景, Vector2(403, 288))
	_鼠标键(场景, Vector2(350, 80), true)
	_鼠标移(场景, Vector2(12, 299))
	_检查(合成._拖拽可放 and 合成._拖拽目标区域 == "背包", "工具可拖回共用背包")
	_鼠标键(场景, Vector2(12, 299), false)
	_检查(合成.文字.text.is_empty(), "材料和工具全部取出后预测区恢复为空")
	_真实点击(场景, Vector2(381, 302))
	_检查(道具B.get_parent() == 场景._已放容器 and 道具B.position == 场景.网格原点, "返回主界面后背包道具回到原网格")

	var 按下 := InputEventMouseButton.new()
	按下.button_index = MOUSE_BUTTON_LEFT
	按下.button_mask = MOUSE_BUTTON_MASK_LEFT
	按下.pressed = true
	按下.position = Vector2(320, 120)
	按下.global_position = 按下.position
	场景.get_viewport().push_input(按下)
	var 抬起 := InputEventMouseButton.new()
	抬起.button_index = MOUSE_BUTTON_LEFT
	抬起.pressed = false
	抬起.position = Vector2(320, 120)
	抬起.global_position = 抬起.position
	场景.get_viewport().push_input(抬起)
	await get_tree().process_frame
	_检查(场景._营业中, "在门位置真实点击可开门")
	_检查(场景._营业中, "点击门后进入营业")
	_检查(not 装饰层.visible, "营业后墙面区域隐藏")
	_检查(not 客人框.visible, "人物未接入时开店不显示客人")
	_检查(not 需求气泡.visible, "人物未接入时不显示需求气泡")
	_检查(场景.get_node("主场景_开门").visible, "营业后切到开门背景")
	_检查(not 场景.get_node("主场景_闭门").visible, "营业后闭门背景隐藏")
	_检查(not 门点击.disabled, "营业中门仍可点击")
	_真实点击(场景, Vector2(320, 120))
	await get_tree().process_frame
	_检查(场景.等客遮罩.visible and 场景.等客菜单.visible and 场景._营业中, "营业中真实点击门打开等客菜单而不是关门")
	for 按钮名 in ["等15分钟", "等1小时", "提前关门"]:
		var 按钮: Button = 场景.等客菜单.get_node(按钮名)
		_检查(not 按钮.disabled, "%s 文字按钮可用" % 按钮名)
	_检查(场景.等客菜单.get_node("等15分钟").text == "15min" and 场景.等客菜单.get_node("等1小时").text == "1h" and 场景.等客菜单.get_node("提前关门").text == "关门", "点门三段全部使用统一清晰字体文字")
	_检查(场景.等客遮罩.z_index > 桌子.z_index, "等客菜单位于桌子素材上层")
	_检查(场景.等客遮罩.get_global_rect() == Rect2(Vector2.ZERO, Vector2(640, 360)), "等客菜单使用全屏输入遮罩")
	_检查(is_equal_approx(场景.等客遮罩.get_node("压暗").color.a, 0.55), "点门菜单打开时背景压暗55%")
	_检查(场景.等客菜单.get_global_rect() == Rect2(Vector2(285, 87), Vector2(56, 71)), "点门菜单保持三段56×71布局")
	_检查(场景.等客菜单.get_node_or_null("等到收摊") == null, "已删除到收摊入口")
	_检查(场景.等客菜单.get_node_or_null("点门图") == null, "点门图片文字节点已移除")
	_真实点击(场景, Vector2(24, 24))
	await get_tree().process_frame
	_检查(not 暂停遮罩.visible and not 场景.等客遮罩.visible and 场景._营业中, "点击菜单外取消且不会穿透打开暂停")

	# 人物由玩家自行处理，当前工程不加载、不显示任何旧人物素材。
	_检查(场景.NPC立绘路径.is_empty(), "旧人物清单已全部撤下")
	_检查(立绘.texture == null, "场景不再引用旧人物贴图")
	_检查(立绘.stretch_mode == TextureRect.STRETCH_KEEP_ASPECT_CENTERED and 立绘.expand_mode == TextureRect.EXPAND_IGNORE_SIZE, "空立绘节点保留原比例显示设置")
	场景._来客人()
	await get_tree().process_frame
	_检查(not 客人框.visible and not 需求气泡.visible, "空人物清单不会显示客人或气泡")
	_检查(场景.get_node("客人点击").disabled, "空人物清单不会启用客人点击")

	场景.设置营业时长(1)
	TimeState.设置分钟(TimeState.当前分钟 + 60)
	await get_tree().process_frame
	_检查(场景._已到收摊时间, "营业时间到后进入收摊时间")
	_检查(场景.外出箭头.visible and not 场景.外出点击.disabled, "营业到点且开门时显示外出箭头")
	_检查(not 门点击.disabled, "营业时间到后门恢复可点")
	_检查(not 需求气泡.visible, "无人物时营业结束不显示离场气泡")

	场景._客人离场()
	await get_tree().process_frame
	_检查(not 客人框.visible, "时间到后客人自己离开")
	_检查(not 需求气泡.visible, "客人离开后需求气泡隐藏")
	场景._来客人()
	await get_tree().process_frame
	_检查(not 客人框.visible, "收摊时间后不再来客")

	门点击.pressed.emit()
	await get_tree().process_frame
	_检查(not 场景._营业中, "玩家点门后才关店")
	_检查(场景.get_node("主场景_闭门").visible, "关店后切回闭门背景")
	_检查(not 门点击.disabled, "关店后门可再次打开")
	_检查(not 场景.外出箭头.visible, "关门后外出箭头隐藏")
	门点击.pressed.emit()
	await get_tree().process_frame
	_检查(场景._营业中 and 场景._已到收摊时间, "营业到点后重新开门仍保持到点状态")
	_检查(场景.外出箭头.visible and not 门点击.disabled, "重新开门后箭头显示且门仍可关闭")
	_鼠标移(场景, Vector2(309, 207))
	await get_tree().process_frame
	_真实点击(场景, Vector2(309, 207))
	await get_tree().process_frame
	_检查(场景.店外页面.visible, "点击外出箭头进入店外场景")
	_检查(not 场景.外出箭头.visible, "店外场景不显示外出箭头")
	_真实点击(场景, Vector2(72, 34))
	await get_tree().process_frame
	_检查(not 场景.店外页面.visible and 场景.外出箭头.visible, "从店外返回后恢复店铺与外出箭头")
	门点击.pressed.emit()
	await get_tree().process_frame
	_检查(not 场景._营业中 and not 场景.外出箭头.visible, "再次关门后箭头消失")
	TimeState.设置分钟(8 * 60)

	场景.get_node("暂停按钮").pressed.emit()
	await get_tree().process_frame
	_检查(暂停遮罩.visible, "暂停按钮打开遮罩")
	# 暂停期间店铺与合成页整体让位，菜单自身仍可操作。
	var 暂停前分钟: int = TimeState.当前分钟
	_检查(场景._操作被等待阻断(), "暂停时进入阻断态")
	_真实点击(场景, Vector2(270, 60))
	await get_tree().process_frame
	_检查(暂停遮罩.visible, "点门区域不会穿透暂停遮罩")
	门点击.pressed.emit()
	await get_tree().process_frame
	_检查(not 场景._营业中, "暂停时点门不切换营业")
	var 拖拽样本: Array = 场景._可拖道具()
	var 拖拽点: Vector2 = 拖拽样本[0].global_position + 拖拽样本[0].size / 2.0
	场景._开始拖拽(拖拽点)
	_检查(场景._拖拽道具 == null, "暂停时不响应道具拖放")
	场景.完成行动()
	_检查(TimeState.当前分钟 == 暂停前分钟, "暂停时不扣行动时间")
	await get_tree().create_timer(0.3).timeout
	_检查(TimeState.当前分钟 == 暂停前分钟, "暂停期间不自动走时")
	场景.打开账本()
	await get_tree().process_frame
	_检查(not 场景.账本页面.visible, "暂停时打不开账本")
	var 主菜单: Control = 场景.get_node("暂停遮罩/主菜单")
	var 设置页: Control = 场景.get_node("暂停遮罩/设置页")
	var 操作页: Control = 场景.get_node("暂停遮罩/操作页")
	_检查(主菜单.visible and not 设置页.visible and not 操作页.visible, "暂停后先显示主菜单")
	_检查(主菜单.get_node("继续游戏").text == "继续游戏" and 主菜单.get_node("游戏设置").text == "游戏设置" and 主菜单.get_node("操作说明").text == "操作说明" and 主菜单.get_node("返回标题").text == "返回标题" and 主菜单.get_node("退出游戏").text == "退出游戏", "暂停主菜单包含指定的五项")
	_检查(主菜单.get_node_or_null("保存游戏") == null and 主菜单.get_node_or_null("读取存档") == null, "暂停菜单没有保存和读取入口")
	_检查(主菜单.get_node("返回标题").disabled, "返回标题保留按钮且等待标题页接入")
	var 可视按钮: Button = 场景.get_node("暂停遮罩/设置页/可视")
	var 可视区域: Control = 场景.get_node("可视区域")
	_检查(not 可视按钮.button_pressed and not 可视区域.visible, "可视功能默认关闭")
	_检查(可视区域.get_child_count() == 5, "可视层保留四组虚线和一个文字底层")
	var 可视文字: Control = 场景.get_node("可视区域/文字")
	_检查(可视文字.get_child_count() == 5, "交易、合成和右侧道具各一个文字，抽屉两格各一个")
	_检查(可视文字.get_child(0).text == "交易" and 可视文字.get_child(1).text == "合成" and 可视文字.get_child(2).text == "道具" and 可视文字.get_child(3).text == "抽屉" and 可视文字.get_child(4).text == "抽屉", "各区域只保留指定文字，新按钮显示合成")
	var 对应中心: Array[Vector2] = [场景.get_node("可视区域/交易虚线").position, 合成按钮.position + 合成按钮.size / 2.0, 场景.get_node("可视区域/道具虚线2").position, 场景._抽屉格[0].position + 场景._抽屉格[0].size / 2.0, 场景._抽屉格[1].position + 场景._抽屉格[1].size / 2.0]
	var 文字全部居中 := true
	for i in 对应中心.size():
		var 文字: Label = 可视文字.get_child(i)
		if 文字.position + 文字.size / 2.0 != 对应中心[i] or 文字.horizontal_alignment != HORIZONTAL_ALIGNMENT_CENTER or 文字.vertical_alignment != VERTICAL_ALIGNMENT_CENTER or 文字.mouse_filter != Control.MOUSE_FILTER_IGNORE:
			文字全部居中 = false
	_检查(文字全部居中, "交易、合成和道具位于对应区域正中，抽屉位于各自格子正中")
	_检查(可视文字.get_child(0).get_theme_font_size("font_size") == 14 and 可视文字.get_child(2).get_theme_font_size("font_size") == 14, "交易和道具文字已放大")
	_检查(可视文字.get_child(1).get_theme_font_size("font_size") == 6, "合成文字大小适配最新圆形按钮")
	var 文字颜色一致 := true
	for 文字节点 in 可视文字.get_children():
		if 文字节点.get_theme_color("font_color") != Color8(22, 11, 1):
			文字颜色一致 = false
	_检查(文字颜色一致, "所有文字颜色与虚线边框颜色相同")
	_检查(可视区域.z_index > 场景.get_node("桌子_最上层").z_index and 可视区域.z_index < 场景._抽屉格层.z_index and 可视区域.z_index < 场景._测试道具容器.z_index and 可视区域.z_index < 场景._交易高光容器.z_index, "可视层只做底衬，不盖道具与高光")
	_真实点击(场景, Vector2(320, 150))
	await get_tree().process_frame
	_检查(not 主菜单.visible and 设置页.visible and not 操作页.visible, "游戏设置进入独立设置页")
	_真实点击(场景, Vector2(320, 154))
	await get_tree().process_frame
	_检查(可视按钮.button_pressed and 可视区域.visible, "设置页按钮开启可视")
	_检查(可视按钮.text == "可视：开", "可视按钮显示当前开启状态")
	场景.get_node("暂停遮罩/设置页/返回").pressed.emit()
	await get_tree().process_frame
	_检查(主菜单.visible and not 设置页.visible, "设置页返回暂停主菜单")
	_真实点击(场景, Vector2(320, 192))
	await get_tree().process_frame
	_检查(not 主菜单.visible and 操作页.visible and "左键拖拽" in 场景.get_node("暂停遮罩/操作页/说明").text, "操作说明显示独立说明页")
	场景.get_node("暂停遮罩/操作页/返回").pressed.emit()
	await get_tree().process_frame
	_检查(主菜单.visible and not 操作页.visible, "说明页返回暂停主菜单")
	场景.get_node("暂停遮罩/主菜单/继续游戏").pressed.emit()
	await get_tree().process_frame
	_检查(not 暂停遮罩.visible and 可视区域.visible, "继续游戏后可视状态保持")
	_检查(not 场景._操作被等待阻断(), "继续游戏后退出阻断态")
	场景._开始拖拽(拖拽点)
	_检查(场景._拖拽道具 != null, "继续游戏后恢复道具拖放")
	场景._结束拖拽()
	场景.get_node("暂停按钮").pressed.emit()
	await get_tree().process_frame
	场景.get_node("暂停遮罩/主菜单/游戏设置").pressed.emit()
	await get_tree().process_frame
	_真实点击(场景, Vector2(320, 154))
	await get_tree().process_frame
	_检查(not 可视按钮.button_pressed and not 可视区域.visible, "再次点击关闭全部虚线和文字")
	_检查(可视按钮.text == "可视：关", "可视按钮显示当前关闭状态")
	场景.get_node("暂停遮罩/设置页/返回").pressed.emit()
	场景.get_node("暂停遮罩/主菜单/继续游戏").pressed.emit()
	await get_tree().process_frame
	_检查(not 暂停遮罩.visible, "继续游戏关闭暂停菜单")

	# 睡觉：使用玩家提供的睡觉时间原图，左右填写开门与打烊小时。
	_真实点击(场景, Vector2(62, 310))
	await get_tree().process_frame
	_检查(场景.睡觉面板.visible, "点击睡觉区域打开营业时间面板")
	var 睡觉暗罩: ColorRect = 场景.get_node("睡觉面板/遮罩")
	_检查(睡觉暗罩.get_global_rect() == Rect2(Vector2.ZERO, Vector2(640, 360)) and is_equal_approx(睡觉暗罩.color.a, 0.55), "睡觉界面后方全屏压暗55%")
	_检查(场景.睡觉面板.z_index > 场景.合成页面.z_index and 场景.睡觉面板.z_index > 场景.店外页面.z_index, "睡觉界面位于其它页面上方")
	var 睡觉图: TextureRect = 场景.get_node("睡觉面板/睡觉时间图")
	_检查(睡觉图.texture.resource_path == "res://美术/界面/睡觉时间.png" and 睡觉图.texture.get_size() == Vector2(278, 82) and 睡觉图.position == Vector2(181, 139), "睡觉时间原图278×82居中显示")
	var 开门输入: LineEdit = 场景.get_node("睡觉面板/睡觉时间图/开门输入")
	var 打烊输入: LineEdit = 场景.get_node("睡觉面板/睡觉时间图/打烊输入")
	var 睡觉确认: Button = 场景.get_node("睡觉面板/睡觉时间图/确认")
	_检查(场景.睡觉面板.get_node_or_null("睡觉时间图/过渡箭头") == null, "斜杠本身代表箭头，不额外叠加箭头")
	_检查(开门输入.placeholder_text.is_empty() and 打烊输入.placeholder_text.is_empty(), "两个输入框都不显示占位数字")
	_检查(开门输入.position.x + 开门输入.size.x / 2.0 == 70.0, "开门输入对准左侧输入线中心")
	_检查(打烊输入.position.x + 打烊输入.size.x / 2.0 == 214.0, "打烊输入对准右侧输入线中心")
	_检查(睡觉确认.disabled, "营业时间未填完时右勾不可确认")
	开门输入.text = "10"
	开门输入.text_changed.emit("10")
	打烊输入.text = "18"
	打烊输入.text_changed.emit("18")
	_检查(not 睡觉确认.disabled, "开门和打烊填写有效后右勾可用")
	打烊输入.text = "10"
	打烊输入.text_changed.emit("10")
	_检查(睡觉确认.disabled, "开门等于打烊时不能确认")
	打烊输入.text = "18"
	打烊输入.text_changed.emit("18")
	var 睡前分钟 := TimeState.当前分钟
	_真实点击(场景, Vector2(243, 207))
	_检查(not 场景.睡觉面板.visible and TimeState.当前分钟 == 睡前分钟, "左叉返回上一步且不推进时间")
	_真实点击(场景, Vector2(62, 310))
	_检查(睡觉确认.disabled, "重新打开需重新填写营业时间")
	开门输入.text = "10"
	开门输入.text_changed.emit("10")
	打烊输入.text = "18"
	打烊输入.text_changed.emit("18")
	_真实点击(场景, Vector2(398, 207))
	_检查(not 场景.睡觉面板.visible and 场景.get_node("时间过渡遮罩").visible, "右勾确认后先渐黑并自动睡觉")
	if 场景._时段补间 and 场景._时段补间.is_running():
		await 场景._时段补间.finished
	_检查(TimeState.当前分钟 == 10 * 60 and 场景.营业时长小时 == 8, "醒来准确到达到达开门时间并应用营业时段")
	_检查(not 场景._营业中 and not 场景._已到收摊时间, "醒来后店铺闭门并重置营业到点状态")
	_检查(not 场景.外出箭头.visible and not 场景.店外页面.visible, "醒来后外出箭头和店外页面都隐藏")

	print("RESULT  ", "全部通过" if _失败 == 0 else "%d 项失败" % _失败)
	get_tree().quit(0 if _失败 == 0 else 1)
