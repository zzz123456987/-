extends Node2D
## 独立镜头验收：一屏跟随、地图边界、植物遮挡与实际运行截图；不接入正式店铺。

const 地表层 = preload("res://美术/测试/店外地表层.png")
const 主角测试脚本 = preload("res://场景/测试/测试_镜头主角.gd")
const 树冠 = [
	preload("res://美术/测试/植物_树冠.png"),
	preload("res://美术/测试/植物_树冠_2.png"),
	preload("res://美术/测试/植物_树冠_3.png"),
	preload("res://美术/测试/植物_树冠_4.png"),
]
const 灌木 = [
	preload("res://美术/测试/植物_灌木.png"),
	preload("res://美术/测试/植物_灌木_2.png"),
	preload("res://美术/测试/植物_灌木_3.png"),
]
const 高草丛 = [
	preload("res://美术/测试/植物_高草丛.png"),
	preload("res://美术/测试/植物_高草丛_2.png"),
	preload("res://美术/测试/植物_高草丛_3.png"),
]
const 截图目录 := "C:/Users/Lenovo/Desktop/开发/工具/"

var 玩家: CharacterBody2D
var 镜头: Camera2D
var _植物数量 := 0


func _ready() -> void:
	get_window().size = Vector2i(1280,720)
	_创建地图()
	_创建玩家()
	var 参数 := OS.get_cmdline_user_args()
	if 参数.has("--逻辑自测"):
		call_deferred("_逻辑自测")
	elif 参数.has("--演示"):
		call_deferred("_自动演示")


func _创建地图() -> void:
	var 地面 := Sprite2D.new()
	地面.texture = 地表层
	地面.centered = false
	地面.z_index = -100
	add_child(地面)

	var 树位置 := [
		Vector2(390,150), Vector2(610,130), Vector2(550,270), Vector2(870,230), Vector2(990,270),
		Vector2(1070,430), Vector2(1530,430), Vector2(810,890), Vector2(1150,810), Vector2(1370,910),
	]
	for i in 树位置.size():
		_放置植物(树冠[i % 树冠.size()], 树位置[i])
	_放置植物(灌木[0], Vector2(1160,640))
	_放置植物(灌木[1], Vector2(2000,800))
	_放置植物(灌木[2], Vector2(2180,240))
	_放置植物(高草丛[0], Vector2(680,840))
	_放置植物(高草丛[1], Vector2(1360,840))
	_放置植物(高草丛[2], Vector2(1900,760))

	# 屋顶在地表层中，测试时禁止穿过小屋。
	var 小屋碰撞 := StaticBody2D.new()
	小屋碰撞.position = Vector2(80,540)
	var 碰撞 := CollisionShape2D.new()
	var 形状 := RectangleShape2D.new()
	形状.size = Vector2(120,120)
	碰撞.shape = 形状
	小屋碰撞.add_child(碰撞)
	add_child(小屋碰撞)


func _放置植物(贴图: Texture2D, 位置: Vector2) -> void:
	var 植物 := Sprite2D.new()
	植物.texture = 贴图
	植物.position = 位置
	植物.scale = Vector2(4,4)
	植物.z_index = 20
	add_child(植物)
	_植物数量 += 1


func _创建玩家() -> void:
	玩家 = CharacterBody2D.new()
	玩家.set_script(主角测试脚本)
	玩家.position = Vector2(180,540)
	add_child(玩家)
	镜头 = Camera2D.new()
	镜头.limit_left = 0
	镜头.limit_top = 0
	镜头.limit_right = 2560
	镜头.limit_bottom = 1080
	镜头.position_smoothing_enabled = false
	玩家.add_child(镜头)
	镜头.make_current()


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo and event.keycode == KEY_ESCAPE:
		get_tree().quit()


func _移动验证() -> bool:
	var 动作组 := [
		["test_move_right"], ["test_move_left"], ["test_move_up"], ["test_move_down"],
		["test_move_right", "test_move_up"], ["test_move_right", "test_move_down"],
		["test_move_left", "test_move_up"], ["test_move_left", "test_move_down"],
	]
	var 方向组 := [
		Vector2.RIGHT, Vector2.LEFT, Vector2.UP, Vector2.DOWN,
		Vector2(1, -1), Vector2(1, 1), Vector2(-1, -1), Vector2(-1, 1),
	]
	var 名称组 := ["右", "左", "上", "下", "右上", "右下", "左上", "左下"]
	var 通过 := true
	for i in 动作组.size():
		玩家.position = Vector2(1280,540)
		玩家.velocity = Vector2.ZERO
		await get_tree().physics_frame
		var 初始位置 := 玩家.position
		for 动作 in 动作组[i]:
			Input.action_press(动作)
		for _帧 in 15:
			await get_tree().physics_frame
		for 动作 in 动作组[i]:
			Input.action_release(动作)
		var 位移 := 玩家.position - 初始位置
		var 期望方向: Vector2 = 方向组[i]
		var 单方向通过 := 位移.length() > 10.0 and 位移.normalized().dot(期望方向.normalized()) > 0.995
		print(("PASS  " if 单方向通过 else "FAIL  ") + 名称组[i] + "平移")
		通过 = 通过 and 单方向通过
	玩家.velocity = Vector2.ZERO
	玩家.position = Vector2(180,540)
	await get_tree().physics_frame
	print("PASS  主角八方向移动与镜头跟随" if 通过 else "FAIL  主角八方向移动与镜头跟随")
	return 通过


func _逻辑自测() -> void:
	await get_tree().process_frame
	var 通过 := await _移动验证()
	通过 = 通过 and 镜头.limit_right == 2560 and 镜头.limit_bottom == 1080
	通过 = 通过 and _植物数量 == 16 and 地表层.get_size() == Vector2(2560,1080)
	print("镜头逻辑自测通过" if 通过 else "镜头逻辑自测失败")
	get_tree().quit(0 if 通过 else 1)


func _自动演示() -> void:
	await get_tree().process_frame
	if not await _移动验证():
		get_tree().quit(1)
		return
	var 成功 := await _保存镜头("镜头_01_小屋.png")
	玩家.position = Vector2(390,150)
	成功 = await _保存镜头("镜头_02_树冠.png") and 成功
	玩家.position = Vector2(1360,840)
	成功 = await _保存镜头("镜头_03_草丛.png") and 成功
	玩家.position = Vector2(1840,840)
	成功 = await _保存镜头("镜头_04_海岸.png") and 成功
	玩家.position = Vector2(1300,220)
	成功 = await _保存镜头("镜头_05_高山.png") and 成功
	玩家.position = Vector2(2120,420)
	成功 = await _保存镜头("镜头_06_洞穴.png") and 成功
	玩家.position = Vector2(470,880)
	成功 = await _保存镜头("镜头_07_垃圾场.png") and 成功
	print("镜头实际截图完成" if 成功 else "镜头截图存在失败")
	get_tree().quit(0 if 成功 else 1)


func _保存镜头(文件名: String) -> bool:
	await get_tree().process_frame
	await get_tree().process_frame
	await RenderingServer.frame_post_draw
	var 图片 := get_viewport().get_texture().get_image()
	var 结果 := 图片.save_png(截图目录 + 文件名)
	print("保存镜头：", 文件名, "  结果=", 结果)
	return 结果 == OK
