window.jssor_1_slider_init = function () {

    var jssor_1_SlideoTransitions = [
        [{ b: 0, d: 1000, x: -460, e: { x: 7 } }],
        [{ b: 500, d: 1000, y: 265, e: { y: 7 } }],
        [{ b: 0, d: 1000, y: 360, e: { y: 7 } }],
        [{ b: -1, d: 1, x: 30, p: { x: { o: 33, r: 0.5 } } }, { b: 1000, d: 500, o: 1, p: { o: { o: 32, r: 0.5 } } }, { b: 1500, d: 500, x: 0, o: 1, e: { x: 3 }, p: { x: { dl: 0 } } }],
        [{ b: -1, d: 1, x: 30, p: { x: { o: 33, r: 0.5 } } }, { b: 2000, d: 500, o: 1, p: { o: { o: 32, r: 0.5 } } }, { b: 2500, d: 500, x: 0, o: 1, e: { x: 3 }, p: { x: { dl: 0 } } }],
        [{ b: -1, d: 1, sX: 2, sY: 2 }, { b: 0, d: 600, o: 1, sX: 1, sY: 1, e: { sX: 6, sY: 6 } }],
        [{ b: 300, d: 600, o: 1 }],
        [{ b: 0, d: 600, y: 87, e: { y: 6 } }],
        [{ b: 600, d: 600, o: 1 }],
        [{ b: 600, d: 600, rp: 1 }],
        [{ b: -1, d: 1, x: -10 }, { b: 600, d: 600, x: 0, o: 1, e: { x: 6 } }],
        [{ b: -1, d: 1, ls: -0.5 }, { b: 600, d: 600, ls: 0, e: { ls: 6 } }],
        [{ b: -1, d: 1, x: -10 }, { b: 1100, d: 600, x: 0, o: 1, e: { x: 6 } }],
        [{ b: -1, d: 1, ls: -0.5 }, { b: 1100, d: 600, ls: 0, e: { ls: 6 } }],
        [{ b: -1, d: 1, x: -10 }, { b: 1600, d: 600, x: 0, o: 1, e: { x: 6 } }],
        [{ b: -1, d: 1, ls: -0.5 }, { b: 1600, d: 600, ls: 0, e: { ls: 6 } }],
        [{ b: 0, d: 1000, y: -151, e: { y: 7 } }],
        [{ b: -1, d: 1, x: 50 }, { b: 1000, d: 500, x: 0, o: 1, e: { x: 7, o: 7 }, p: { x: { dl: 0.8 }, o: { dl: 0.8 } } }],
        [{ b: -1, d: 1, x: 50 }, { b: 1500, d: 500, x: 0, o: 1, e: { x: 7, o: 7 }, p: { x: { dl: 0.8 }, o: { dl: 0.8 } } }],
        [{ b: 1500, d: 500, x: 540 }]
    ];

    var jssor_1_options = {
        $AutoPlay: 1,
        $SlideDuration: 800,
        $SlideEasing: $Jease$.$OutQuint,
        $CaptionSliderOptions: {
            $Class: $JssorCaptionSlideo$,
            $Transitions: jssor_1_SlideoTransitions
        },
        $ArrowNavigatorOptions: {
            $Class: $JssorArrowNavigator$
        },
        $BulletNavigatorOptions: {
            $Class: $JssorBulletNavigator$
        }
    };

    var jssor_1_slider = new $JssorSlider$("jssor_1", jssor_1_options);

    /*#region responsive code begin*/

    var MAX_WIDTH = 980;

    function ScaleSlider() {
        var containerElement = jssor_1_slider.$Elmt.parentNode;
        var containerWidth = containerElement.clientWidth;

        if (containerWidth) {

            var expectedWidth = Math.min(MAX_WIDTH || containerWidth, containerWidth);

            jssor_1_slider.$ScaleWidth(expectedWidth);
        }
        else {
            window.setTimeout(ScaleSlider, 30);
        }
    }

    ScaleSlider();

    $Jssor$.$AddEvent(window, "load", ScaleSlider);
    $Jssor$.$AddEvent(window, "resize", ScaleSlider);
    $Jssor$.$AddEvent(window, "orientationchange", ScaleSlider);
    /*#endregion responsive code end*/
};
document.addEventListener('DOMContentLoaded', function () {
    var mainSnowflake = document.querySelector('.snowflake');
    if (!mainSnowflake) return;

    mainSnowflake.style.cursor = 'pointer';

    mainSnowflake.addEventListener('click', function () {
        for (var i = 0; i < 15; i++) {
            createFallingSnow();
        }
    });
});

function createFallingSnow() {
    var snow = document.createElement('div');
    snow.className = 'falling-snow';
    snow.textContent = '\u2744'; // ❄ character
    snow.style.left = Math.random() * 100 + 'vw';
    snow.style.fontSize = (10 + Math.random() * 10) + 'px';
    snow.style.animationDuration = (3 + Math.random() * 2) + 's';
    document.body.appendChild(snow);

    setTimeout(function () {
        snow.remove();
    }, 5500);
}
$(document).on('click', '.toggle-eye', function () {
    var $wrapper = $(this).closest('.password-wrapper');
    var $input = $wrapper.find('input');
    var isPassword = $input.attr('type') === 'password';

    $input.attr('type', isPassword ? 'text' : 'password');

    $(this).html(isPassword
        ? '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M17.94 17.94A10.07 10.07 0 0112 20c-7 0-11-8-11-8a18.45 18.45 0 015.06-5.94M9.9 4.24A9.12 9.12 0 0112 4c7 0 11 8 11 8a18.5 18.5 0 01-2.16 3.19m-6.72-1.07a3 3 0 11-4.24-4.24"/><line x1="1" y1="1" x2="23" y2="23"/></svg>'
        : '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/></svg>'
    );
});
document.addEventListener('DOMContentLoaded', function () {
    var lily = document.getElementById('lily');
    if (!lily) return;
    lily.addEventListener('click', function () {
        lily.classList.toggle('open');
    });
});
