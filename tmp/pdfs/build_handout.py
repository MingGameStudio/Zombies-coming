from pathlib import Path
from xml.sax.saxutils import escape
from reportlab.pdfgen import canvas
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, PageBreak, Preformatted
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'output/pdf/Unity_FPS_后坐力学生操作讲义.pdf'
OUT.parent.mkdir(parents=True, exist_ok=True)
pdfmetrics.registerFont(TTFont('CN', 'C:/Windows/Fonts/msyh.ttc'))
pdfmetrics.registerFont(TTFont('CNBold', 'C:/Windows/Fonts/msyhbd.ttc'))
pdfmetrics.registerFont(TTFont('Code', 'C:/Windows/Fonts/consola.ttf'))
styles = {
    'title': ParagraphStyle('title', fontName='CNBold', fontSize=21, leading=30, spaceAfter=12),
    'heading': ParagraphStyle('heading', fontName='CNBold', fontSize=13, leading=20, spaceBefore=9, spaceAfter=5),
    'body': ParagraphStyle('body', fontName='CN', fontSize=10.5, leading=17, spaceAfter=5, wordWrap='CJK'),
    'check': ParagraphStyle('check', fontName='CN', fontSize=10, leading=17, borderColor=colors.HexColor('#bbbbbb'), borderWidth=.5, borderPadding=7, spaceBefore=3, spaceAfter=9, wordWrap='CJK'),
    'code': ParagraphStyle('code', fontName='Code', fontSize=8.5, leading=11.5, backColor=colors.HexColor('#f3f3f3'), borderPadding=8, spaceBefore=5, spaceAfter=10),
}
story=[]
def p(text, style='body'): story.append(Paragraph(escape(text), styles[style]))
def h(text): p(text,'heading')
def check(text): p('验证：'+text,'check')
def code(text): story.append(Preformatted(text.strip(),styles['code']))
def page(title, subtitle):
    if story: story.append(PageBreak())
    p(title,'title'); p(subtitle)

page('Unity FPS 后坐力操作讲义','第一部分 · 镜头上抬与自动回正 / 操作准备')
p('学习目标：一次开枪触发镜头上抬和枪模型后移；连续射击可累积效果，停止射击后自动恢复。每完成一步，先验证，再继续。')
p('重要：当前项目已实现这些功能。阅读和验证时不要重复添加组件或 Fire() 调用。从未实现版本练习时，再按顺序完成全部操作。','check')
h('1. 打开场景，确认原有功能')
p('打开 Assets/Starter Assets/Sample/FirstPersonController/Playground.unity。进入 Play 模式，确认移动、鼠标瞄准、射击和音效正常，然后退出 Play 模式再修改。')
check('游戏能正常运行，Console 没有红色报错。')
h('2. 认识三个对象的分工')
p('PlayerCapsule：处理角色移动、鼠标转向和射击。\nPlayerCameraRoot：原来的相机跟随目标。\nPlayerFollowCamera：控制 Cinemachine 相机。'.replace('\n','；'))
p('本项目的射击方法 Shoot() 位于 FirstPersonController.cs 中。只添加后坐力连接代码，不改鼠标控制、射线检测、声音或原有射击时机。')
h('3. 创建镜头后坐力子对象')
p('在 PlayerCameraRoot 下创建空对象 RecoilPivot。局部 Position 和 Rotation 都设为 (0, 0, 0)，Scale 设为 (1, 1, 1)。父对象继续负责鼠标瞄准，子对象负责额外上抬。')
check('RecoilPivot 是 PlayerCameraRoot 的子对象；创建后画面没有发生位移或旋转。')
h('4. 调整 Cinemachine 跟随目标')
p('把 PlayerFollowCamera 的 Tracking Target 改为 RecoilPivot。本项目已有的 CinemachineThirdPersonFollow 会继承目标旋转，无需添加新组件。')
p('FirstPersonController 的 CinemachineCameraTarget 必须仍指向原来的 PlayerCameraRoot。')
check('运行后，鼠标仍能正常控制视角。')

page('镜头后坐力：脚本与连接','第一部分 · 继续 / 完成后测试单发与累积')
h('5. 创建 CameraRecoil.cs，挂到 RecoilPivot')
p('保存目录：Assets/Starter Assets/Runtime/FirstPersonController/Scripts。脚本放在此处，可与控制器处于同一程序集。')
code('''using UnityEngine;

[DefaultExecutionOrder(-100)]
public class CameraRecoil : MonoBehaviour
{
    [Min(0f)] public float kickAngle = 2f;
    [Min(0f)] public float recoverySpeed = 10f;
    [Min(0f)] public float maxKick = 8f;
    private float _recoil;

    public void Fire()
    {
        _recoil = Mathf.Clamp(_recoil + kickAngle, 0f, maxKick);
    }

    private void LateUpdate()
    {
        transform.localRotation = Quaternion.Euler(-_recoil, 0f, 0f);
        _recoil = Mathf.MoveTowards(
            _recoil, 0f, recoverySpeed * Time.deltaTime);
    }
}''')
p('kickAngle：每枪增加 2°；recoverySpeed：每秒恢复 10°；maxKick：最多累积 8°。负 X 旋转使镜头上抬；执行顺序 -100 让后坐力先于 Cinemachine 更新。')
check('编译无报错，RecoilPivot 的 Inspector 显示三个参数。')
h('6. 在 FirstPersonController 中连接射击')
p('在类中增加字段，在已有 Start() 中获取组件：')
code('''private CameraRecoil _cameraRecoil;

// Add inside the existing Start():
_cameraRecoil =
    CinemachineCameraTarget.GetComponentInChildren<CameraRecoil>();''')
p('在 Shoot() 的射线检测和命中处理结束后，添加下面这一句。必须位于“命中目标”的 if 外面，确保打空也触发。')
code('_cameraRecoil?.Fire();')
check('单击：上抬后自动恢复。恢复时移动鼠标：瞄准正常。快速连续单击：可累积但不超过 8°。')
p('不易观察累积时，可临时把 recoverySpeed 设为 2，测试后恢复为 10。当前是一击一枪，按住鼠标不会自动连发；原有相机噪声会产生轻微晃动，可临时关闭以检查回正。')

page('枪模型后移与平滑恢复','第二部分 · 不新增 Pivot，不修改枪的初始姿态')
h('7. 确认枪模型与初始 Transform')
p('找到 Main Camera 的直接子对象 blaster-e。保留它的局部 Position 和 Rotation，不要重置 Transform。')
p('参考位置：(0.576840103, -0.341318846, 2.8859148)。\n参考旋转：(13.3446655, 155.277023, 354.867584)。'.replace('\n',' '))
p('Inspector 可能显示等价角度，例如 -5.132° 与 354.868° 表示相同方向，不必手动改写。')
check('枪仍显示在原来的持枪位置。')
h('8. 创建 GunRecoil.cs，直接挂到枪模型')
p('脚本保存到与 CameraRecoil.cs 相同的 Scripts 文件夹。')
code('''using UnityEngine;

public class GunRecoil : MonoBehaviour
{
    [Min(0f)] public float kickDistance = 0.08f;
    [Min(0f)] public float returnSpeed = 14f;
    [Min(0f)] public float maxKickDistance = 0.16f;

    private Vector3 _initialLocalPosition;

    private void Awake()
    {
        _initialLocalPosition = transform.localPosition;
    }

    public void Fire()
    {
        Vector3 position = transform.localPosition;
        position.z = Mathf.Max(position.z - kickDistance,
            _initialLocalPosition.z - maxKickDistance);
        transform.localPosition = position;
    }

    private void LateUpdate()
    {
        transform.localPosition = Vector3.Lerp(
            transform.localPosition, _initialLocalPosition,
            returnSpeed * Time.deltaTime);
    }
}''')
p('Awake() 记住原位置。Fire() 减小相对于父相机的局部 Z，让枪朝相机后移。LateUpdate() 用 Lerp 逐渐恢复。returnSpeed 是插值恢复速度，不是米/秒。')
p('不使用 transform.forward 或 Translate()，因为枪模型自身的旋转会影响这类移动方向。此脚本完全不修改旋转。')
check('进入 Play 模式但不开枪：枪的位置和旋转保持不变。')

page('连接枪后坐力与最终验收','第二部分 · 继续 / 两种效果一起测试')
h('9. 在射击脚本中增加组件引用')
p('在 FirstPersonController 类中增加以下字段：')
code('[SerializeField] private GunRecoil _gunRecoil;')
p('选中 PlayerCapsule，在 First Person Controller 组件中找到 Gun Recoil 字段，把挂有 GunRecoil 的枪模型拖进去。')
check('Gun Recoil 字段已显示枪模型的组件引用，不是 None。')
h('10. 每次射击同时触发两种效果')
p('在 Shoot() 中，相机后坐力调用旁边增加枪后坐力调用。若第一句已经存在，不要重复添加。两个调用都在命中判断外面。')
code('''_cameraRecoil?.Fire();
_gunRecoil?.Fire();''')
check('朝靶子和空处各开一枪：镜头上抬，同时枪朝相机方向后移。')
h('11. 验证后移距离与恢复')
p('单击后，枪立即后移再平滑恢复。快速连续点击时，后移量可以累积，但不超过 0.16。停止射击后，局部位置逐渐接近 Awake() 记录的初始位置。')
p('初始局部 Z 约为 2.8859148，允许的最小 Z 约为 2.7259148（初始 Z 减去 0.16）。LateUpdate() 会立即开始恢复，因此 Inspector 不一定正好显示这个极限值。')
check('局部 Z 不低于约 2.7259148；局部 Rotation 始终不变。需要更容易观察累积时，可暂时降低 returnSpeed，测试后改回 14。')
h('12. 最终验收清单（逐项打勾）')
for text in ['鼠标瞄准、角色移动和跳跃正常。','打中和打空都会触发两种后坐力，每枪各触发一次。','镜头恢复到鼠标当前控制的瞄准方向。','枪模型恢复原来的局部位置，局部旋转保持不变。','快速连续射击可累积效果，并遵守各自上限。','枪声、枪口特效、命中特效和目标销毁仍正常。']:
    p('[  ] '+text)
h('排查提示')
p('枪不动：检查 GunRecoil 是否挂在枪上、Gun Recoil 引用是否已赋值。效果过强：检查 Fire() 是否重复调用。只有命中才生效：检查调用是否误放进命中 if。视角异常：检查原相机目标引用是否被改动。')
p('打印建议：A4 纵向，按实际大小或适合可打印区域打印；可双面打印。本讲义代码用于说明当前实现，不需要重复添加。')

def footer(c,doc):
    c.setStrokeColor(colors.HexColor('#cccccc')); c.line(42,39,A4[0]-42,39)
    c.setFont('CN',8); c.setFillColor(colors.HexColor('#555555'))
    c.drawString(42,25,'Unity FPS 学生实验讲义 · 相机后坐力与枪模型后移')
    c.drawRightString(A4[0]-42,25,f'{doc.page} / 4')

doc=SimpleDocTemplate(str(OUT),pagesize=A4,rightMargin=44,leftMargin=44,topMargin=35,bottomMargin=52,title='Unity FPS 后坐力学生操作讲义',author='Unity FPS 教学')
doc.build(story,onFirstPage=footer,onLaterPages=footer)
print('PDF generated successfully')
