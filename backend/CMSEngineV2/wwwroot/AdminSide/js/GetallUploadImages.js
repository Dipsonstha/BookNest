$(function () {
    $(document).ready(function () {
        $(".imgresize").on('click', function (e) {
            function getUrlParam(paramName) {
                var reParam = new RegExp('(?:[\?&]|&)' + paramName + '=([^&]+)', 'i');
                var match = window.location.search.match(reParam);
                return (match && match.length > 1) ? match[1] : null;
            }
            var urlImage = $(this).attr("id");
            var funcNum = getUrlParam('CKEditorFuncNum');
            window.opener.CKEDITOR.tools.callFunction(funcNum, urlImage);
            window.close();
        });
    });
    $(document).ready(function () {
        $(".returnImage").on('click', function (e) {
            function getUrlParam(paramName) {
                var reParam = new RegExp('(?:[\?&]|&)' + paramName + '=([^&]+)', 'i');
                var match = window.location.search.match(reParam);
                return (match && match.length > 1) ? match[1] : null;
            }
            var urlImage = $(this).attr("id");
            var funcNum = getUrlParam('CKEditorFuncNum');
            window.opener.CKEDITOR.tools.callFunction(funcNum, urlImage);
            window.close();
        });
    });
});