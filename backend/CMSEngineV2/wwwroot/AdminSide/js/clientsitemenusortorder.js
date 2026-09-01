//Website Menu Order Sortable
$(document).ready(function () {
    $('#menuparentsortable').sortable({
        update: function (event, ui) {
            $(this).children().each(function (index) {
                if ($(this).attr('data-position') != (index + 1)) {
                    $(this).attr('data-position', (index + 1)).addClass('updated');
                }
            });
            saveNewMenuPosition();
        }
    });
});
function saveNewMenuPosition() {
    var positions = [];
    $('.updated').each(function () {
        let addobj = {
            menuguid: $(this).attr('data-index'),
            neworderid: parseInt($(this).attr('data-position'))
        }
        positions.push(addobj);


        $(this).removeClass('updated');
    });
    var UpdatedOrder = new Object();
    UpdatedOrder.Update = 1;
    UpdatedOrder.Position = positions;

    $.ajax({
        url: '/clientsitemenu/updatesitemenuorder',
        method: 'POST',
        contentType: "application/json",
        dataType: "json",
        data: JSON.stringify(UpdatedOrder),
        success: function (response) {
            console.log(response);
        },
        //failure: function (response) {
        //    alert(response.responseText);
        //    console.log('failure');

        //},
        //error: function (response) {
        //    alert('success');
        //}
    });
}

$(document).ready(function () {
    $('.menuchildsortable').sortable({
        update: function (event, ui) {
            $(this).children().each(function (index) {
                if ($(this).attr('data-position') != (index + 1)) {
                    $(this).attr('data-position', (index + 1)).addClass('childupdated');
                }
            });
            saveNewMenuChildPosition();
        }
    });
});
//$(document).ready(function () {
//    $('.navmenu').sortable({
//        update: function (event, ui) {
//            $(this).children().each(function (index) {
//                if ($(this).attr('data-position') != (index + 1)) {
//                    $(this).attr('data-position', (index + 1)).addClass('childupdated');
//                }
//            });
//            saveNewMenuChildPosition();
//        }
//    });
//    $('.navsubmenu').sortable({
//        update: function (event, ui) {
//            $(this).children().each(function (index) {
//                if ($(this).attr('data-position') != (index + 1)) {
//                    $(this).attr('data-position', (index + 1)).addClass('childupdated');
//                }
//            });
//            saveNewMenuChildPosition();
//        }
//    });
//});


function saveNewMenuChildPosition() {
    var positions = [];
    $('.childupdated').each(function () {
        let addobj = {
            menuguid: $(this).attr('data-index'),
            neworderid: parseInt($(this).attr('data-position'))
        }
        positions.push(addobj);
        $(this).removeClass('childupdated');
    });
    var UpdatedOrder = new Object();
    UpdatedOrder.Update = 1;
    UpdatedOrder.Position = positions;

    $.ajax({
        url: '/clientsitemenu/updatechildsitemenuorder',
        method: 'POST',
        contentType: "application/json",
        dataType: "json",
        data: JSON.stringify(UpdatedOrder),
        success: function (response) {
            console.log(response);
        },
    });
}