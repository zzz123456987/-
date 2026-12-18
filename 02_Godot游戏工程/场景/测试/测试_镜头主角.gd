extends CharacterBody2D
## 仅用于镜头与遮挡验证的正方形色块，不是正式主角素材。

const 移动速度 := 120.0
const 左 := "test_move_left"
const 右 := "test_move_right"
const 上 := "test_move_up"
const 下 := "test_move_down"


func _ready() -> void:
	z_index = 10
	_绑定移动键(左, KEY_LEFT, KEY_A)
	_绑定移动键(右, KEY_RIGHT, KEY_D)
	_绑定移动键(上, KEY_UP, KEY_W)
	_绑定移动键(下, KEY_DOWN, KEY_S)
	var 碰撞 := CollisionShape2D.new()
	var 形状 := RectangleShape2D.new()
	形状.size = Vector2(8, 8)
	碰撞.shape = 形状
	add_child(碰撞)
	queue_redraw()


func _绑定移动键(动作: String, 方向键: Key, 字母键: Key) -> void:
	if InputMap.has_action(动作):
		return
	InputMap.add_action(动作)
	for 键值 in [方向键, 字母键]:
		var 按键 := InputEventKey.new()
		按键.physical_keycode = 键值
		InputMap.action_add_event(动作, 按键)


func _physics_process(_delta: float) -> void:
	var 方向 := Input.get_vector(左, 右, 上, 下)
	velocity = 方向 * 移动速度
	move_and_slide()
	position.x = clampf(position.x, 8.0, 2552.0)
	position.y = clampf(position.y, 8.0, 1072.0)


func _draw() -> void:
	# 黑边黄色正方形，右上方亮点只用于辨认朝向。
	draw_rect(Rect2(-8, -8, 16, 16), Color("263238"))
	draw_rect(Rect2(-6, -6, 12, 12), Color("f2c14e"))
	draw_rect(Rect2(2, -6, 3, 3), Color("fff4d6"))
