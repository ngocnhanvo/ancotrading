<%@ Page Language="C#" AutoEventWireup="true" CodeFile="inc-kehoach-xuathang.aspx.cs" Inherits="inc_kehoach_xuathang" %>
<%@ Register src="jqGrid.ascx" tagname="jqGrid" tagprefix="uc1" %>
<%@ Import Namespace="System.Linq" %>
<%@ Import Namespace="System.Data" %>
<%@ Import Namespace="System.Data.SqlClient" %> 


<%
    LinqDBDataContext db = new LinqDBDataContext();
    // phân quyền theo nhóm
    String manv = UserUtils.getUser(Context);
    nhanvien nv = db.nhanviens.FirstOrDefault(p => p.manv.Equals(manv));
    String strAccountSelect = "";
    System.Collections.Generic.List<String> lstAccount = LinqUtils.GetUserListInGroup(manv);
    strAccountSelect += "<select>";
    foreach (String item in lstAccount)
    {
        strAccountSelect += String.Format("<option value=\"{0}\">{0}</option>", item);
    }
    strAccountSelect += "</select>";
%>
<style type="text/css">
	td.nxh_xxn{
		font-weight:bold !important;
		color: red;
	}
	
	td.xnbb_dnow{
		font-weight:bold !important;
		color: red;
	}
	
	td.xnbbHT_dnow{
		font-weight:bold !important;
		color: blue;
	}

	#grid_ds_kehoachxuathang tr.jqgrow > td,
	#grid_ds_kehoachxuathang_frozen tr.jqgrow > td {
		vertical-align: middle;
	}
</style>
<script>
	function fileKiemFinal(cellvalue, options, loai) {
        var count = parseInt(cellvalue, 10) || 0;
        var label = count > 0 ? 'Tệp (' + count + ')' : 'Đính kèm';
        return '<a href="#" class="final-file-link" onclick="moFileKiemFinal(\''
            + String(options.rowId).replace(/'/g, "\\'") + '\', \'' + loai + '\'); return false;">'
            + label + '</a>';
    }

    function fileKiemFinalKhach(cellvalue, options) {
        return fileKiemFinal(cellvalue, options, 'KHACH_KIEM_FINAL');
    }

    function fileKiemFinalXuong(cellvalue, options) {
        return fileKiemFinal(cellvalue, options, 'XUONG_KIEM_FINAL');
    }

    function themDongFileKiemFinal(formid, rowid, fieldName, label, loai, insertAfterSelector) {
        formid.find('#tr_' + fieldName).remove();
        var row = $('<tr></tr>').attr('id', 'tr_' + fieldName).addClass('FormData');
        row.append($('<td></td>').addClass('CaptionTD').text(label));
        var dataCell = $('<td></td>').addClass('DataTD');
        var button = $('<button type="button" class="ui-button ui-widget ui-state-default ui-corner-all">Đính kèm / xem tệp</button>');
        button.click(function () { moFileKiemFinal(rowid, loai); });
        dataCell.append(button);
        row.append(dataCell);

        var insertAfter = formid.find(insertAfterSelector);
        if (insertAfter.length) {
            insertAfter.after(row);
        } else {
            formid.find('#TblGrid_grid_ds_kehoachxuathang').append(row);
        }
        return row;
    }

    function moFileKiemFinal(keHoachId, loai) {
        var isKhach = loai === 'KHACH_KIEM_FINAL';
        var title = isKhach ? 'File Attach Khách kiểm final' : 'File Attach Xưởng kiểm final';
        var dialogId = 'dialog-file-kiem-final-' + loai;
        $('#' + dialogId).remove();

        var dialog = $('<div id="' + dialogId + '" title="' + title + '"></div>');
        var notice = $('<div class="ui-state-highlight" style="padding:7px; margin-bottom:8px"></div>')
            .text('Chọn tệp PDF, Word, Excel, ảnh hoặc ZIP; tối đa 20 MB cho mỗi tệp.');
        var picker = $('<input type="file" multiple="multiple" />');
        var uploadButton = $('<button type="button">Tải tệp lên</button>');
        var status = $('<div style="margin-top:8px"></div>');
        var list = $('<ul style="margin:10px 0; padding-left:20px"></ul>');
        dialog.append(notice).append(picker).append(' ').append(uploadButton).append(status).append(list).appendTo('body');

        function taiDanhSach() {
            list.empty();
            status.text('Đang tải danh sách tệp...');
            $.getJSON('Controllers/KeHoachXuatHangController.ashx', { action: 'listfinalfiles', khxh: keHoachId, loai: loai })
                .done(function (result) {
                    if (!result || !result.success) {
                        status.text((result && result.message) || 'Không thể tải danh sách tệp.');
                        return;
                    }
                    status.text(result.files.length ? '' : 'Chưa có tệp đính kèm.');
                    $.each(result.files, function (_, file) {
                        var item = $('<li></li>');
                        var download = $('<a target="_blank">Tải về: </a>')
                            .attr('href', file.url)
                            .text('Tải về: ' + file.name);
                        var deleteButton = $('<button type="button" style="margin-left:8px">Xóa</button>');
                        deleteButton.click(function () {
                            if (!confirm('Bạn có chắc muốn xóa file "' + file.name + '"?')) return;

                            deleteButton.prop('disabled', true);
                            status.text('Đang xóa tệp...');
                            $.ajax({
                                url: 'Controllers/KeHoachXuatHangController.ashx?action=deletefinalfile',
                                type: 'POST',
                                dataType: 'json',
                                data: { id: file.id, khxh: keHoachId, loai: loai }
                            }).done(function (deleteResult) {
                                if (deleteResult && deleteResult.success) {
                                    $('#grid_ds_kehoachxuathang').trigger('reloadGrid');
                                    alert('Đã xóa file thành công');
                                    taiDanhSach();
                                } else {
                                    status.text((deleteResult && deleteResult.message) || 'Không thể xóa tệp.');
                                    deleteButton.prop('disabled', false);
                                }
                            }).fail(function () {
                                status.text('Không thể xóa tệp.');
                                deleteButton.prop('disabled', false);
                            });
                        });
                        item.append(download).append(deleteButton).appendTo(list);
                    });
                })
                .fail(function () { status.text('Không thể tải danh sách tệp.'); });
        }

        uploadButton.click(function () {
            if (!picker[0].files || !picker[0].files.length) {
                status.text('Hãy chọn ít nhất một tệp.');
                return;
            }
            var data = new FormData();
            data.append('khxh', keHoachId);
            data.append('loai', loai);
            $.each(picker[0].files, function (_, file) { data.append('files', file); });
            uploadButton.prop('disabled', true);
            status.text('Đang tải tệp lên...');
            $.ajax({
                url: 'Controllers/KeHoachXuatHangController.ashx?action=uploadfinalfiles',
                type: 'POST',
                data: data,
                dataType: 'json',
                processData: false,
                contentType: false
            }).done(function (result) {
                status.text((result && result.message) || 'Không thể tải tệp lên.');
                if (result && result.success) {
                    picker.val('');
                    $('#grid_ds_kehoachxuathang').trigger('reloadGrid');
                    taiDanhSach();
                    alert('Lưu thành công');
                }
            }).fail(function () {
                status.text('Không thể tải tệp lên.');
            }).always(function () {
                uploadButton.prop('disabled', false);
            });
        });

        dialog.dialog({ width: 560, height: 400, modal: true, close: function () { $(this).remove(); } });
        taiDanhSach();
    }

	function nxh_xxn(cellvalue, options, rowObject) {
		setTimeout(function(){
		var nxh = $('#grid_ds_kehoachxuathang').jqGrid('getCell', options.rowId, 'ngayxonghang');
		var xxn = $('#grid_ds_kehoachxuathang').jqGrid('getCell', options.rowId, 'ngayxonghang_xxn');
		var trangthai = $('#grid_ds_kehoachxuathang').jqGrid('getCell', options.rowId, 'md_trangthai_id');
		
		var arr_nxh = nxh.toString().split('/'), arr_xxn = xxn.toString().split('/');
		
		var date_nxh = new Date(arr_nxh[2] + '-' + arr_nxh[1] + '-' + arr_nxh[0]);

		var date_xxn = new Date(arr_xxn[2] + '-' + arr_xxn[1] + '-' + arr_xxn[0]);
		
		var date = (date_nxh - date_xxn)/1000/(3600*24);
		
		if (trangthai.indexOf("SOANTHAO") >= 0)
		{
			if( Math.round(date) > 3){
				if(cellvalue != '' & cellvalue != null) {
					$('#'+options.rowId).find('td:eq(' + (Number(options.pos) + 1) + ')').addClass("nxh_xxn");
				}
			}
		}
		
		
		}, 100);
		if(cellvalue == null)
			cellvalue = '';
		return cellvalue;
	}
	
	function xnbb_dnow(cellvalue, options, rowObject) {
		setTimeout(function() {
			var grid = $('#grid_ds_kehoachxuathang');
			var xnb = grid.jqGrid('getCell', options.rowId, 'ngayxacnhanbaobi');
			var sctDH = grid.jqGrid('getCell', options.rowId, 'c_donhang_id');
			var trangthai = grid.jqGrid('getCell', options.rowId, 'md_trangthai_id');
			var khongkhachkiem = grid.jqGrid('getCell', options.rowId, 'khongkhachkiem');
			khongkhachkiem = khongkhachkiem == null ? '' : khongkhachkiem.toString().toLowerCase();
			
			var arr_xnb = xnb.toString().split('/');
			
			var date_xnb = new Date(arr_xnb[2] + '-' + arr_xnb[1] + '-' + arr_xnb[0]);
			
			var date_n = new Date();
			
			var date = (date_xnb - date_n)/1000/(3600*24);

			if (trangthai.indexOf("SOANTHAO") >= 0)
			{
				var count = sctDH.toString().indexOf('_SR-');
				var rowCell = $('#'+options.rowId).find('td:eq(' + (Number(options.pos)) + ')');

				if(khongkhachkiem == 'true') {
					rowCell.removeClass('xnbb_dnow');
					rowCell.addClass("xnbbHT_dnow");
				}
				else if(Math.round(date) <= 7 & count <= -1) {
					if(cellvalue != '' & cellvalue != null) {
						rowCell.removeClass("xnbbHT_dnow");
						rowCell.addClass("xnbb_dnow");
					}
				}
			}
		}, 100);
		if(cellvalue == null)
			cellvalue = '';
		return cellvalue;
	}

    $(document).ready(function() {
        $("#datefrom").datepicker({
            defaultDate: "+1w",
            dateFormat: 'dd/mm/yy',
            changeMonth: true,
            changeYear: true,
            onSelect: function(selectedDate) {
                $("#dateto").datepicker("option", "minDate", selectedDate);
            }
        });
        
        $("#dateto").datepicker({
            defaultDate: "+1w",
            dateFormat: 'dd/mm/yy',
            changeMonth: true,
            changeYear: true,
            onSelect: function(selectedDate) {
                $("#datefrom").datepicker("option", "maxDate", selectedDate);
            }
        });

        $('.btn').button();

        $('#view').click(function() {
            var from = $('#datefrom').val();
            var to = $('#dateto').val();
			var type = $('#dateType').val();
            $('#grid_ds_kehoachxuathang').jqGrid('setGridParam', { url: 'Controllers/KeHoachXuatHangController.ashx?&dateFrom=' + from + '&dateTo=' + to + '&dateType=' + type, page: 1 });
            $('#grid_ds_kehoachxuathang').jqGrid().trigger('reloadGrid');
        });
    });
	
	
	function AuToKetThucKeHoach() {
        var msg = "";
        var id = "null";
		{
            msg = "Có phải bạn muốn tự động kết thúc tất cả kế hoạch có CBM <= 0?";
            var p = '<p><span class="ui-icon ui-icon-info" style="float: left; margin-right: .3em;"></span><span id="dialog-caution">' + msg + '</span></p>';
            var h3 = '<h3 style="padding: 10px" class="ui-state-highlight ui-corner-all">' + p + '<div style="display:none" id="wait"><img style="width:30px; height:30px" src="iconcollection/loading.gif"/></div></h3>';

            // append dialog-taoky to body
            $('body').append('<div title="Thông Báo" id=\"dialog-ketthuc-khxh\">' + h3 + '</div>');

            // create new dialog
            $('#dialog-ketthuc-khxh').dialog({
                modal: true
                , open: function(event, ui) {
                    //hide close button.
                    $(this).parent().children().children('.ui-dialog-titlebar-close').hide();
                }
                , buttons:
                [
                    {
                        id: "btn-active",
                        text: "Có",
                        click: function() {
                            $("#dialog-caution").ajaxStart(function() {
                                $("#wait").css("display", "block");
                                $("#btn-active").button("disable");
                                $("#btn-close").button("disable");
                            });

                            $("#dialog-caution").ajaxComplete(function() {
                                $("#wait").css("display", "none");
                                $("#btn-close span").text("Thoát");
                                $("#btn-close").button("enable");
                            });

                            $.get("Controllers/KeHoachXuatHangController.ashx?action=autostopkh&khxh=" + id, function(result) {
                                //$('#dialog-caution').css({ 'color': 'green' });
                                $('#dialog-ketthuc-khxh').find('#dialog-caution').html(result);
                                $('#grid_ds_kehoachxuathang').jqGrid().trigger('reloadGrid');
                            });
                        }
                    },
                    {
                        id: "btn-close",
                        text: "Không",
                        click: function() {
                            $(this).dialog("destroy").remove();
                        }
                    }
                ]
            });
        }
    }

    function KetThucKeHoach() {
        var msg = "";
        var id = $('#grid_ds_kehoachxuathang').jqGrid('getGridParam', 'selrow');

        if (id == null) {
            msg = "Hãy chọn 1 kế hoạch mà bạn muốn kết thúc.!";
            // append dialog-taoky to body
            $('body').append('<div title="Thông Báo" id=\"dialog-ketthuc-khxh\"><h3>' + msg + '</h3></div>');

            // create new dialog
            $('#dialog-ketthuc-khxh').dialog({
                modal: true
                , open: function(event, ui) {
                    //hide close button.
                    $(this).parent().children().children('.ui-dialog-titlebar-close').hide();
                }
                , buttons: {
                    'Thoát': function() {
                        $(this).dialog("destroy").remove();
                    }
                }
            });
        } else {
            msg = "Có phải bạn muốn kết thúc kế hoạch này.?";
            var p = '<p><span class="ui-icon ui-icon-info" style="float: left; margin-right: .3em;"></span><span id="dialog-caution">' + msg + '</span></p>';
            var h3 = '<h3 style="padding: 10px" class="ui-state-highlight ui-corner-all">' + p + '<div style="display:none" id="wait"><img style="width:30px; height:30px" src="iconcollection/loading.gif"/></div></h3>';

            // append dialog-taoky to body
            $('body').append('<div title="Thông Báo" id=\"dialog-ketthuc-khxh\">' + h3 + '</div>');

            // create new dialog
            $('#dialog-ketthuc-khxh').dialog({
                modal: true
                , open: function(event, ui) {
                    //hide close button.
                    $(this).parent().children().children('.ui-dialog-titlebar-close').hide();
                }
                , buttons:
                [
                    {
                        id: "btn-active",
                        text: "Có",
                        click: function() {
                            $("#dialog-caution").ajaxStart(function() {
                                $("#wait").css("display", "block");
                                $("#btn-active").button("disable");
                                $("#btn-close").button("disable");
                            });

                            $("#dialog-caution").ajaxComplete(function() {
                                $("#wait").css("display", "none");
                                $("#btn-close span").text("Thoát");
                                $("#btn-close").button("enable");
                            });

                            $.get("Controllers/KeHoachXuatHangController.ashx?action=stopkh&khxh=" + id, function(result) {
                                //$('#dialog-caution').css({ 'color': 'green' });
                                $('#dialog-ketthuc-khxh').find('#dialog-caution').html(result);
                                $('#grid_ds_kehoachxuathang').jqGrid().trigger('reloadGrid');
                            });
                        }
                    },
                    {
                        id: "btn-close",
                        text: "Không",
                        click: function() {
                            $(this).dialog("destroy").remove();
                        }
                    }
                ]
            });
        }
    }
    

    function activeKHXH() {
        var msg = "";
        var id = $('#grid_ds_kehoachxuathang').jqGrid('getGridParam', 'selrow');

        if (id == null) {
            msg = "Bạn hãy chọn 1 đơn hàng mà bạn muốn hiệu lực.!";
            // append dialog-taoky to body
            $('body').append('<div title="Thông Báo" id=\"dialog-active-po\"><h3>' + msg + '</h3></div>');

            // create new dialog
            $('#dialog-active-po').dialog({
                modal: true
                , open: function(event, ui) {
                    //hide close button.
                    $(this).parent().children().children('.ui-dialog-titlebar-close').hide();
                }
                , buttons: {
                    'Thoát': function() {
                        $(this).dialog("destroy").remove();
                    }
                }
            });
        } else {
            msg = "Hiệu lực kế hoạch xuất hàng?";
            var p = '<p><span class="ui-icon ui-icon-info" style="float: left; margin-right: .3em;"></span><span id="dialog-caution">' + msg + '</span></p>';
            var h3 = '<h3 style="padding: 10px" class="ui-state-highlight ui-corner-all">' + p + '<div style="display:none" id="wait"><img style="width:30px; height:30px" src="iconcollection/loading.gif"/></div></h3>';

            // append dialog-taoky to body
            $('body').append('<div title="Thông Báo" id=\"dialog-active-kh\">' + h3 + '</div>');

            // create new dialog
            $('#dialog-active-kh').dialog({
                modal: true
                , open: function(event, ui) {
                    //hide close button.
                    $(this).parent().children().children('.ui-dialog-titlebar-close').hide();
                }
                , buttons:
                [
                    {
                        id: "btn-active",
                        text: "Có",
                        click: function() {
                            $("#dialog-caution").ajaxStart(function() {
                                $("#wait").css("display", "block");
                                $("#btn-active").button("disable");
                                $("#btn-close").button("disable");
                            });

                            $("#dialog-caution").ajaxComplete(function() {
                                $("#wait").css("display", "none");
                                $("#btn-close span").text("Thoát");
                                $("#btn-close").button("enable");
                            });

                            $.get("Controllers/KeHoachXuatHangController.ashx?action=activekh&khxh=" + id, function(result) {
                                //$('#dialog-caution').css({ 'color': 'green' });
                                $('#dialog-active-kh').find('#dialog-caution').html(result);
                                $('#grid_ds_kehoachxuathang').jqGrid().trigger('reloadGrid');
                            });
                        }
                    },
                    {
                        id: "btn-close",
                        text: "Không",
                        click: function() {
                            $(this).dialog("destroy").remove();
                        }
                    }
                ]
            });
        }
    }

    $('#print-kehoach').click(function() {
		var id = $('#grid_ds_kehoachxuathang').jqGrid('getGridParam', 'selrow');
        var from = $('#datefrom').val();
        var to = $('#dateto').val();
		var type = $('#dateType').val();
		
        var name = 'dialog-print-kehoach';
        var title = 'Trích xuất dữ liệu';
        var content = `<table style="width:100%">
                                <tr>
                                    <td>
										<input id="printRequired" type="radio" name="rdoPrintType" value="printRequired" checked="checked" /> 
										<label for="printRequired">In kế hoạch</label>
										<input id="printRequired2" type="radio" name="rdoPrintType" value="printRequired2" /> 
										<label for="printRequired2">In kế hoạch excel</label>
                                        <fieldset style="padding:10px">
                                        <input type="checkbox" id="chkOnlyUser" name="chkOnlyUser" />
                                        <label for="chkOnlyUser">Lọc theo người lập</label><br/>
                                        <span id="lstuser"><%= strAccountSelect %></span><br/><br/>
										<input type="checkbox" id="chkPartner" name="chkPartner" />
                                        <label for="chkPartner">Lọc theo nhà cung ứng</label>
										<br/><span id="lstpartner"></span>
										<br/><table style="margin: 10px 0 0 0px;"><tr><td><input type="checkbox" name="ST" id="ST" /></td>
                                        <td>Soạn thảo</td>
                                        <td><input type="checkbox" name="HL" id="HL" /></td>
                                        <td>Hiệu lực</td>
                                        <td><input type="checkbox" name="KT" id="KT" /></td>
                                        <td>Kết thúc</td></tr></table>
										</fieldset>
                                    </td>
                                </tr>
                                <tr>
                                    <td>
										<input id="printProInfo" type="radio" name="rdoPrintType" value="printProInfo"/> <label for="printProInfo">In thông tin sản phẩm</label>
                                    </td>
                                </tr>
								<tr>
									<td>
										<input id="printYC" type="radio" name="rdoPrintType" value="printYC" /> <label for="printYC">In yêu cầu xuất hàng</label>
									</td>
								</tr>
                        </table>`;
        $.get("Controllers/PartnerController.ashx?action=getoption&isncc=1",
            function (result) {
                $('#lstpartner').append(result)
            });

        $('body').append('<div title="' + title + '" id="' + name + '">' + content + '</div>');
        $('#' + name).dialog({
            modal: true
            , open: function (event, ui) {
                //hide close button.
                $(this).parent().children().children('.ui-dialog-titlebar-close').hide();
            }
            , buttons: [
                {
                    id: "btn-print-ok",
                    text: "In",
                    click: function () {
                        var printType = $('input[name=rdoPrintType]:checked', '#dialog-print-kehoach').val();
                        var useUser = $('input[name=chkOnlyUser]:checked', '#dialog-print-kehoach').val();
                        var usePartner = $('input[name=chkPartner]:checked', '#dialog-print-kehoach').val();

                        //trang thai
                        var tt_ST = $('input[name=ST]:checked', '#dialog-print-kehoach').val();
                        var tt_HL = $('input[name=HL]:checked', '#dialog-print-kehoach').val();
                        var tt_KT = $('input[name=KT]:checked', '#dialog-print-kehoach').val();

                        var md_doitackinhdoanh_id = $('#lstpartner select').val();
                        var manv = $('#lstuser select').val();
                        var printURL = "PrintControllers/";
                        var windowSize = "width=700,height=700,scrollbars=yes";
                        if (typeof printType != 'undefined') {
                            if (printType == "printRequired" | printType == "printRequired2") {
                                if (from && to) {
                                    if (printType == "printRequired")
                                        printURL += "InKeHoachXuatHang/";
                                    else
                                        printURL += "InKeHoachXuatHang/KHXH_Excel.aspx";

                                    window.open(printURL + "?from=" + from + "&to=" + to
                                        + (typeof usePartner != 'undefined' ? ("&md_doitackinhdoanh_id=" + md_doitackinhdoanh_id) : '')
                                        + (typeof useUser != 'undefined' ? ("&manv=" + manv) : '')
                                        + "&dateType=" + type
                                        + "&tt_ST=" + tt_ST
                                        + "&tt_HL=" + tt_HL
                                        + "&tt_KT=" + tt_KT
                                        , "In Kế Hoạch Xuất Hàng", windowSize);

                                    /*if (typeof usePartner != 'undefined') {
                                        window.open(printURL + "?from=" + from + "&to=" + to + "&md_doitackinhdoanh_id=" + md_doitackinhdoanh_id + "&dateType=" + type, "In Kế Hoạch Xuất Hàng", windowSize);
                                    } else {
                                        window.open(printURL + "?from=" + from + "&to=" + to + "&dateType=" + type, "In Kế Hoạch Xuất Hàng", windowSize);
                                    }*/
                                } else {
                                    alert('Bạn chưa chọn "Từ Ngày" hoặc "Đến Ngày"!');
                                }
                            } else if (printType == "printProInfo") {
                                printURL += "InThongTinSanPhamKHXH/";
                                if (id != null) {
                                    window.open(printURL + "?c_kehoachxuathang_id=" + id, "In Kế Hoạch Xuất Hàng", windowSize);
                                } else {
                                    alert('Chưa chọn kế hoạch cần in.!');
                                }
                            } else if (printType == "printYC") {
                                printURL += "InYeuCauXuatHang/";
                                if (id != null) {
                                    window.open(printURL + "?c_kehoachxuathang_id=" + id, "In Phiếu Yêu Cầu Xuất", windowSize);
                                } else {
                                    alert('Chưa chọn kế hoạch cần in.!');
                                }
                            }
                        } else {
                            alert('Hãy chọn cách in.!');
                        }
                    }
                }
                , {
                    id: "btn-print-close",
                    text: "Thoát",
                    click: function () {
                        $(this).dialog("destroy").remove();
                    }
                }
            ]
        });
    });

    function dupEditKeHoachXH(rowid) {

        var grid = $('#grid_ds_kehoachxuathang');
        var colModel = grid.jqGrid('getGridParam', 'colModel');

        $.each(colModel, function (i, col) {

            if (!col || !col.name)
                return;

            // Bỏ các cột hệ thống của jqGrid
            if (col.name === 'rn' ||
                col.name === 'cb' ||
                col.name === 'subgrid')
                return;

            // File Attach mở popup tải tệp trực tiếp tại ô lưới.
            // Không đưa HTML liên kết vào form chỉnh sửa của jqGrid.
            if (col.name === 'file_kiem_final_khach' ||
                col.name === 'file_kiem_final_xuong') {
                grid.jqGrid('setColProp', col.name, { editable: false });
                return;
            }

            // Chỉ hiển thị ở lưới chính, không đưa vào popup chỉnh sửa.
            if (col.name === 'ngaytrenhat' ||
                col.name === 'bhchs' ||
                col.name === 'hxnxh') {
                grid.jqGrid('setColProp', col.name, { editable: false });
                return;
            }

            // Các cột kỹ thuật đang hidden thì không hiện popup
            if (col.hidden === true)
                return;

            // Lưu trạng thái editable ban đầu
            // Chỉ thực hiện lần đầu tiên
            if (typeof col._originalEditable === 'undefined') {
                col._originalEditable = (col.editable === true);
            }

            // ========================================
            // CỘT ĐƯỢC PHÉP CHỈNH SỬA
            // ========================================
            if (col._originalEditable === true) {

                grid.jqGrid('setColProp', col.name, {
                    editable: true
                });

                return;
            }

            // ========================================
            // CỘT KHÔNG ĐƯỢC CHỈNH
            // Nhưng vẫn hiện trong Popup
            // ========================================

            var editoptions = $.extend(
                {},
                col.editoptions || {}
            );

            // Checkbox / Select không hỗ trợ readonly đúng nghĩa
            // nên dùng disabled
            if (col.edittype === 'checkbox' ||
                col.edittype === 'select') {

                editoptions.disabled = 'disabled';

            } else {

                // textbox / textarea
                editoptions.readonly = 'readonly';
            }

            grid.jqGrid('setColProp', col.name, {
                editable: true,
                editoptions: editoptions
            });

        });

        // Mở Popup Edit
        $('#edit_grid_ds_kehoachxuathang').click();
    };

    // jqGrid 4.3 tạo một bảng clone cho frozen columns. Bảng clone này che bảng
    // chính nên cần chuyển các thao tác người dùng về đúng jqGrid gốc.
    var khxhFrozenSearchTimer = null;
    function syncKeHoachXuatHangFrozenRows(grid, frozenGrid) {
        frozenGrid.find('tr.jqgrow').each(function () {
            var frozenRow = $(this);
            var sourceRow = grid.find('tr#' + $.jgrid.jqID(this.id));
            if (!sourceRow.length) return;

            // Nội dung ở bảng chính hoặc frozen có thể dài hơn. Dùng chiều cao lớn
            // nhất cho cả hai bảng để các dòng nằm đúng trên cùng một hàng.
            var rowHeight = Math.max(sourceRow.outerHeight(), frozenRow.outerHeight());
            sourceRow.css('height', rowHeight + 'px');
            frozenRow.css('height', rowHeight + 'px');
        });
    }

    function bindKeHoachXuatHangFrozenEvents() {
        var grid = $('#grid_ds_kehoachxuathang');
        if (!grid.length || !grid[0].p.frozenColumns) return;

        var frozenGrid = $('#grid_ds_kehoachxuathang_frozen');
        var frozenHeader = $(grid[0].grid.fhDiv);
        if (!frozenGrid.length) return;

        syncKeHoachXuatHangFrozenRows(grid, frozenGrid);

        frozenGrid.off('click dblclick')
            .on('click.khxhfrozen', 'tr.jqgrow', function () {
                grid.jqGrid('setSelection', this.id, false);
            })
            .on('dblclick.khxhfrozen', 'tr.jqgrow', function (event) {
                event.preventDefault();
                event.stopImmediatePropagation();
                grid.jqGrid('setSelection', this.id, false);
                dupEditKeHoachXH(this.id);
                return false;
            });

        function triggerFrozenToolbar(source) {
            // Đồng bộ về header gốc để tương thích cả jqGrid thường và frozen grid.
            if (source && source.id) {
                $(grid[0].grid.hDiv).find('#' + source.id).val($(source).val());
            }
            if (khxhFrozenSearchTimer) window.clearTimeout(khxhFrozenSearchTimer);
            khxhFrozenSearchTimer = window.setTimeout(function () {
                if (typeof grid[0].triggerToolbar === 'function') {
                    grid[0].triggerToolbar();
                }
            }, 250);
        }

        // Bảo đảm ô lọc trên header frozen dùng đúng dữ liệu đang nhập.
        frozenHeader.find('input').off('keydown keypress keyup input change')
            .on('keyup.khxhfrozen input.khxhfrozen change.khxhfrozen', function (event) {
                if (event.which === 13) event.preventDefault();
                triggerFrozenToolbar(this);
            });
        frozenHeader.find('select').off('change')
            .on('change.khxhfrozen', function () { triggerFrozenToolbar(this); });
    }
</script>



    <table class="ui-widget-header" style="width:100%; height:40px">
        <tr>
            <td>
                <table>
                    <tr>
                        <td style="width:50px"></td>
                        <td style="width:80px">Từ Ngày</td>
                        <td><input id ="datefrom" /></td>
                        <td style="width:50px"></td>
                        <td style="width:80px">Đến Ngày</td>
                        <td><input id ="dateto" /></td>
                        <td style="width:50px"></td>
						<td>
							<select id="dateType" style="padding: 2px; margin-right: 20px;">
								<option value="0">Lọc theo shipmenttime (KH)</option>
								<option value="1">Lọc theo ngày xong hàng</option>
							</select>
						</td>
						
                        <td><button id="view" class="btn">Xem Kế Hoạch</button></td>
                        <td><button id="print-kehoach" class="btn">In</button></td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
    <uc1:jqGrid  ID="grid_ds_kehoachxuathang" 
            SortName="c_kehoachxuathang_id" 
            UrlFileAction="Controllers/KeHoachXuatHangController.ashx" 
            GridComplete = "var o = $(this).parent().parent().parent().parent().parent(); $(this).setGridHeight($(o).height() - 105);
                var gridData = jQuery('#grid_ds_kehoachxuathang');
                var ids = gridData.jqGrid('getDataIDs');
                for (var i = 0, il = ids.length; i &lt; il; i++) {
                    var ret = gridData.jqGrid('getRowData', ids[i], true);
                }
                gridData.closest('.ui-jqgrid').find('.ui-jqgrid-labels .ui-jqgrid-sortable')
                    .each(function () {
                        $(this).contents().filter(function () {
                            return this.nodeType === 3;
                        }).each(function () {
                            var label = $.trim(this.nodeValue).toLowerCase();
                            this.nodeValue = label.length
                                ? label.charAt(0).toUpperCase() + label.slice(1)
                                : label;
                        });
                    })
                    .css('text-transform', 'none');
                 if (!gridData[0].p.frozenColumns) {
                     gridData.jqGrid('setFrozenColumns');
                 }
                 window.setTimeout(bindKeHoachXuatHangFrozenEvents, 0);
                createRightPanel('grid_ds_kehoachxuathang'); 
            "
            FuncActive="activeKHXH"
            FuncKetThuc="KetThucKeHoach"
            FuncAutoKetThuc="AuToKetThucKeHoach"
            RowNumbers="true"
            OndblClickRow = "dupEditKeHoachXH"
            ColModel = "[
            {
                fixed: true, name: 'c_kehoachxuathang_id', label: 'c_kehoachxuathang_id'
                , index: 'c_kehoachxuathang_id'
                , frozen: true
                , width: 100
                , editable:true
                , edittype: 'text'
                , key: true
                , hidden:true
            },
            {
                 fixed: true, name: 'md_trangthai_id', label: 'TT', hidden: true
                 , index: 'kh.md_trangthai_id'
                 , frozen: true
                 , editable: false
                 , width: 100
                 , edittype: 'text'
                 , editoptions: { readonly: 'readonly' }
                 , formatter: 'imagestatus'
                 , align:'center'
                 , search : true
                 , stype : 'select'
                 , searchoptions:{sopt:['in'], value:'SOANTHAO,HIEULUC:SOẠN THẢO & HIỆU LỰC;:[ALL];SOANTHAO:SOẠN THẢO;HIEULUC:HIỆU LỰC;KETTHUC:KẾT THÚC' }
            },
            {
                 fixed: true, name: 'nguoilap', label: 'Người lập'
                 , index: 'nv.hoten'
                 , editable: false
                 , width: 100
                 , edittype: 'text'
            },
			{
                fixed: true, name: 'khachhang', label: 'Khách hàng'
                , index: 'khachhang.ma_dtkd'
                , frozen: true
                , width: 100
                , editable: false
                , edittype: 'text'
                , editoptions: { readonly: 'readonly' }
            },
            {
                fixed: true, name: 'c_donhang_id', label: 'P/O'
                // Bộ lọc chạy ở truy vấn nguồn nên cần alias dh.
                // Backend đã tự quy đổi dh.sochungtu sang kh.sochungtu khi sắp xếp phân trang.
                , index: 'dh.sochungtu'
                , frozen: true
                , width: 100
                , editable: false
                , edittype: 'text'
            },

            {
                fixed: true, name: 'c_danhsachdathang_id', label: 'Đơn Đặt Hàng'
                , index: 'kh.c_danhsachdathang_id'
                , frozen: true
                , width: 120
                , editable: false
                , edittype: 'text'
            },
            {
                fixed: true, name: 'dongghep', label: 'Đóng ghép'
                , index: 'piData.dongghep'
                , width: 180
                , editable: false
                , edittype: 'textarea'
                , title: false
            },
            {
                fixed: true, name: 'md_doitackinhdoanh_id', label: 'Nhà cung ứng'
                , index: 'dtkd.ma_dtkd'
                , width: 70
                , editable: true
                , edittype: 'text'
                , editoptions: { readonly: 'readonly' }
            },
            {
                 fixed: true, name: 'chungloaihang', label: 'Chủng loại hàng'
                 , index: 'kh.chungloaihang'
                 , editable: true
                 , width: 50
                 , edittype: 'text'
                 , editoptions: {
                    readonly: 'readonly'
                }
            },

            {
                 fixed: true, name: 'cbm', label: 'CBM'
                 , index: 'kh.cbm'
                 , editable: false
                 , width: 80
                 , edittype: 'text'
                 , align: 'right'
            },
            {
                 fixed: true, name: 'cbm_conlai', label: 'CBM CÒN LẠI'
                 , index: 'kh.cbm_conlai'
                 , editable: false
                 , width: 100
                 , edittype: 'text'
                 , align: 'right'
            },
            {
                 fixed: true, name: 'ngaytrenhat', label: 'NGÀY TRỄ NHẤT HƯỚNG DẪN TEM BAO BÌ'
                 , index: 'kh.ngayxnbaobi'
                 , editable: false
                 , width: 220
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'khongtem', label: 'KHÔNG TEM'
                 , index: 'kh.khongtem'
                 , editable: true
                 , width: 80
                 , edittype: 'checkbox'
                 , align: 'center'
                 , editoptions: { value: 'True:False', defaultValue: 'True' }
                 , formatter: 'checkbox'
            },
            {
                 fixed: true, name: 'ngayxacnhantem', label: 'NGÀY XN TEM'
                 , index: 'kh.ngayxacnhantem'
                 , editable: true
                 , width: 100
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'khongbaobi', label: 'KHÔNG BAO BÌ'
                 , index: 'kh.khongbaobi'
                 , editable: true
                 , width: 100
                 , edittype: 'checkbox'
                 , align: 'center'
                 , editoptions: { value: 'True:False', defaultValue: 'True' }
                 , formatter: 'checkbox'
            },
            {
                 fixed: true, name: 'ketquakiemhang', label: 'KẾT QUẢ KIỂM HÀNG'
                 , index: 'kh.ketquakiemhang'
                 , editable: false
                 , width: 150
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'etd', label: 'Ngày Vận Đơn (ETD)'
                 , index: 'etdData.etd'
                 , editable: false
                 , width: 120
                 , edittype: 'text'
                 , search: false
            },
            {
                 fixed: true, name: 'nhanvienct', label: 'Nhân Viên Chứng Từ'
                 , index: 'kh.nhanvienct'
                 , editable: true
                 , width: 140
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'ngaytao', label: 'Ngày Lập'
                 , index: 'kh.ngaytao'
                 , editable: false
                 , width: 100
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'tre_nv', label: 'Trễ NV'
                 , editable: false
                 , width: 70
                 , edittype: 'text'
                 , align: 'right'
                 , sortable: false
                 , search: false
            },
            {
                 fixed: true, name: 'tre_ncc', label: 'Trễ NCC'
                 , index: 'kh.tre'
                 , editable: false
                 , width: 70
                 , edittype: 'text'
                 , align: 'right'
                 , search: false
            },
            {
                 fixed: true, name: 'cont20', label: '20'
                 , index: 'kh.cont20'
                 , editable: false
                 , width: 50
                 , edittype: 'text'
                 , align: 'right'
                 , formatter: 'integer'
                 , formatoptions: { thousandsSeparator: '', defaultValue: '0' }
            },
            {
                 fixed: true, name: 'cont40', label: '40dc'
                 , index: 'kh.cont40'
                 , editable: false
                 , width: 50
                 , edittype: 'text'
                 , align: 'right'
                 , formatter: 'integer'
                 , formatoptions: { thousandsSeparator: '', defaultValue: '0' }
            },
            {
                 fixed: true, name: 'cont40hc', label: '40hc'
                 , index: 'kh.cont40hc'
                 , editable: false
                 , width: 50
                 , edittype: 'text'
                 , align: 'right'
                 , formatter: 'integer'
                 , formatoptions: { thousandsSeparator: '', defaultValue: '0' }
            },
            {
                 fixed: true, name: 'contle', label: 'LCL'
                 , index: 'kh.contle'
                 , editable: false
                 , width: 50
                 , edittype: 'text'
                 , align: 'right'
                 , formatter: 'integer'
                 , formatoptions: { thousandsSeparator: '', defaultValue: '0' }
            },
            {
                 fixed: true, name: 'shipmenttime', label: 'Shipment time (PO)'
                 , index: 'kh.shipmenttime'
                 , frozen: true
                 , editable: true
                 , width: 100
                 , edittype: 'text'
                 , editoptions: { readonly: 'readonly' }
            },
            {
                 fixed: true, name: 'ngayxonghang_xxn', label: 'NGÀY XONG HÀNG (XXN)'
                 , index: 'kh.ngayxonghang_xxn'
                 , editable: false
                 , width: 120
                 , edittype: 'text'
            },
{
    fixed: true,
    name: 'ngayxonghang',
    label: 'NGÀY XONG HÀNG (D/C)',
    index: 'kh.ngayxonghang',
    editable: true,
    width: 100,
    edittype: 'text',
    editoptions: {
        readonly: 'readonly',

        dataInit: function (elem) {
            $(elem)
                .prop('readonly', true)
                .css({
                    'background-color': '#f0f0f0',
                    'cursor': 'not-allowed'
                });

            // Không cho mở Datepicker
            if ($(elem).hasClass('hasDatepicker')) {
                $(elem).datepicker('destroy');
            }
        }
    }
},
            {
                 fixed: true, name: 'ngaykiem_inline', label: 'NGÀY KIỂM INLINE'
                 , index: 'kh.ngaykiem_inline'
                 , editable: true
                 , width: 110
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'ketquakiem_inline', label: 'KẾT QUẢ KIỂM INLINE'
                 , index: 'kh.ketquakiem_inline'
                 , editable: true
                 , width: 160
                 , edittype: 'textarea'
            },
            {
                 fixed: true, name: 'ngaykiem_loading', label: 'NGÀY KIỂM LOADING'
                 , index: 'kh.ngaykiem_loading'
                 , editable: true
                 , width: 120
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'ketquakiem_loading', label: 'KẾT QUẢ KIỂM LOADING'
                 , index: 'kh.ketquakiem_loading'
                 , editable: true
                 , width: 170
                 , edittype: 'textarea'
            },
            {
                 fixed: true, name: 'ngaykiem_final', label: 'NGÀY KIỂM HÀNG'
                 , index: 'kh.ngaykiemhang'
                 , editable: true
                 , width: 110
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'kiem_final', label: 'KHÁCH KIỂM HÀNG'
                 , index: 'piData.kiem_final'
                 , editable: false
                 , width: 130
                 , edittype: 'checkbox'
                 , align: 'center'
                 , formatter: 'checkbox'
            },
            {
                 fixed: true, name: 'ketquakiem_final', label: 'KHÁCH KIỂM FINAL'
                 , index: 'piData.kiem_final'
                 , editable: false
                 , width: 150
                 , edittype: 'text'
            },
            {
             fixed: true
             , name: 'ngaykiem_final_cuoicung'
             , label: 'NGÀY KHÁCH KIỂM FINAL'
             , index: 'kh.ngaykiem_final_cuoicung'
             , editable: true
             , width: 160
             , edittype: 'text'
             , editoptions: {
                 dataInit: function (elem) {
                     $(elem).datepicker({
                         changeMonth: true,
                         changeYear: true,
                         dateFormat: 'dd/mm/yy'
                     });
                 }
             }
            },
            {
                 fixed: true
                 , name: 'ketquakiem_final_cuoicung'
                 , label: 'KẾT QUẢ KHÁCH KIỂM FINAL'
                 , index: 'kh.ketquakiem_final_cuoicung'
                 , editable: true
                 , width: 200
                 , edittype: 'textarea'
            },
            {
                 fixed: true, name: 'file_kiem_final_khach', label: 'FILE ATTACH KHÁCH'
                 , editable: false
                 , width: 125
                 , align: 'center'
                 , sortable: false
                 , search: false
                 , formatter: fileKiemFinalKhach
            },
            {
                 fixed: true, name: 'xuong_kiem_final', label: 'XƯỞNG KIỂM FINAL'
                 , index: 'kh.xuong_kiem_final'
                 , editable: true
                 , width: 135
                 , edittype: 'checkbox'
                 , editoptions: { value: 'True:False', defaultValue: 'False' }
                 , align: 'center'
                 , formatter: 'checkbox'
            },
            {
                 fixed: true, name: 'ngayxuongkiem_final', label: 'NGÀY XƯỞNG KIỂM FINAL'
                 , index: 'kh.ngayxuongkiem_final'
                 , editable: true
                 , width: 160
                 , edittype: 'text'
                 , editoptions: { dataInit: function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'ketquaxuongkiem_final', label: 'KẾT QUẢ XƯỞNG KIỂM FINAL'
                 , index: 'kh.ketquaxuongkiem_final'
                 , editable: true
                 , width: 210
                 , edittype: 'textarea'
            },
            {
                 fixed: true, name: 'file_kiem_final_xuong', label: 'FILE ATTACH XƯỞNG'
                 , editable: false
                 , width: 130
                 , align: 'center'
                 , sortable: false
                 , search: false
                 , formatter: fileKiemFinalXuong
            },
            {
                 fixed: true, name: 'gui_report_khachhang', label: 'GỬI REPORT KHÁCH HÀNG'
                 , index: 'piData.gui_report_khachhang'
                 , editable: false
                 , width: 160
                 , edittype: 'checkbox'
                 , editoptions: { value: 'True:False', defaultValue: 'False' }
                 , align: 'center'
                 , formatter: 'checkbox'
            },
            {
                 fixed: true, name: 'ngaykeocont_xuathang', label: 'NGÀY KÉO CONT / XUẤT HÀNG'
                 , index: 'keoContData.ngaykeocont_xuathang'
                 , editable: false
                 , width: 155
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'phuntrung_dacbiet', label: 'PHUN TRÙNG ĐẶC BIỆT'
                 , index: 'piData.phuntrung_dacbiet'
                 , editable: false
                 , width: 140
                 , edittype: 'checkbox'
                 , editoptions: { value: 'True:False', defaultValue: 'False' }
                 , align: 'center'
                 , formatter: 'checkbox'
            },
            {
                 fixed: true, name: 'khong_phuntrung', label: 'KHÔNG PHUN TRÙNG'
                 , index: 'piData.khong_phuntrung'
                 , editable: false
                 , width: 125
                 , edittype: 'checkbox'
                 , editoptions: { value: 'True:False', defaultValue: 'False' }
                 , align: 'center'
                 , formatter: 'checkbox'
            },
            {
                 fixed: true, name: 'hanhuongdantem_bb', label: 'HẠN HƯỚNG DẪN TEM/BB'
                 , index: 'piData.hangiaohang_po'
                 , editable: false
                 , width: 145
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'ngayxuongnhantem_bb', label: 'NGÀY XƯỞNG NHẬN TEM/BB'
                 , index: 'temBaobiData.ngayxuongnhantem_bb'
                 , editable: false
                 , width: 165
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'ngayxuongguilayout', label: 'NGÀY XƯỞNG GỬI LAYOUT CHO BH'
                 , index: 'kh.ngayxonghang'
                 , editable: false
                 , width: 150
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'ngayxacnhanlayout', label: 'NGÀY XÁC NHẬN LAYOUT CHO XƯỞNG'
                 , index: 'kh.ngayxonghang'
                 , editable: false
                 , width: 155
                 , edittype: 'text'
            },
            {
                 fixed: true, name: 'ngaycotem_baobi', label: 'NGÀY CÓ TEM/BB'
                 , index: 'kh.ngaycotem_baobi'
                 , editable: true
                 , width: 125
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
			{
                 fixed: true, name: 'ngayxacnhanbaobi', label: 'NGÀY XN BAO BÌ'
                 , index: 'kh.ngayxacnhanbaobi'
                 , editable: true
                 , width: 120
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'ngayBHXN', label: 'NGÀY BÁN HÀNG XNXH'
                 , index: 'kh.ngayBHXN'
                 , frozen: true
                 , editable: false
                 , width: 145
                 , edittype: 'text'
                 , searchoptions: {
                     sopt: ['cn']
                 }
                 , align: 'center'
            },
            {
                 fixed: true, name: 'hxnxh', label: 'Hạn xác nhận XH'
                 , index: 'P.etd'
                 , editable: false
                 , width: 100
                 , edittype: 'text'
                 , editoptions: { dataInit : function (elem) { $(elem).datepicker({ changeMonth: true, changeYear: true, dateFormat: 'dd/mm/yy' }); } }
            },
            {
                 fixed: true, name: 'hccct', label: 'Hạn cung cấp chi tiết'
                 , index: 'keoContData.ngayxuong_cungcap_chitiet'
                 , editable: false
                 , width: 155
                 , edittype: 'text'
            },
            {
                fixed: true, name: 'mota', label: 'Ghi chú'
                , index: 'kh.mota'
                , width: 100
                , editable:true
                , edittype: 'textarea'
                , hidden: false
            },
            {
                fixed: true, name: 'bhchs', label: 'Bán hàng chuyển hồ sơ'
                , index: 'kh.mota'
                , width: 100
                , editable:true
                , edittype: 'textarea'
                , hidden: false
            },
            {
                fixed: true, name: 'nguoitao', label: 'Người tạo'
                , index: 'kh.nguoitao'
                , width: 100
                , editable:false
                , edittype: 'text'
				, hidden: true
            },
            {
                fixed: true, name: 'ngaycapnhat', label: 'Ngày cập nhật'
                , index: 'kh.ngaycapnhat'
                , width: 100
                , editable:false
                , edittype: 'text'
                , hidden: true
            },
            {
                fixed: true, name: 'nguoicapnhat', label: 'Người cập nhật'
                , index: 'kh.nguoicapnhat'
                , width: 100
                , editable:false
                , edittype: 'text'
                , hidden: true
            },
            {
                fixed: true, name: 'hoatdong', hidden: true, label: 'Hoạt động'
                , index: 'kh.hoatdong'
                , width: 100
                , editable:true
                , edittype: 'checkbox'
                , align: 'center'
                , editoptions:{ value:'True:False', defaultValue: 'True' }
                , formatter: 'checkbox'
             }
             ].sort(function (a, b) {
                 var excelOrder = {
                     c_kehoachxuathang_id: 1, md_trangthai_id: 2,
                     khachhang: 3, c_donhang_id: 4,
                     shipmenttime: 4.5, ngayBHXN: 4.6, c_danhsachdathang_id: 4.7,
                     dongghep: 5.5, md_doitackinhdoanh_id: 6, chungloaihang: 7, cbm: 8, cbm_conlai: 9,
                     ngayxonghang_xxn: 11, ngayxonghang: 12,
                     ngaytrenhat: 13, khongtem: 14, ngayxacnhantem: 15, khongbaobi: 16,
                     ngayxacnhanbaobi: 17, ngaykiem_final: 18, kiem_final: 19,
                     ketquakiemhang: 20, etd: 21, nhanvienct: 22, nguoilap: 23,
                     tre_nv: 24, tre_ncc: 25, mota: 26,
                     ngaykiem_inline: 27, ketquakiem_inline: 28,
                     ngaykiem_loading: 29, ketquakiem_loading: 30, 
                     ketquakiem_final: 31,
                    ngaykiem_final_cuoicung: 32,
                    ketquakiem_final_cuoicung: 33,
                    file_kiem_final_khach: 33.1,
                    xuong_kiem_final: 33.2,
                    ngayxuongkiem_final: 33.3,
                    ketquaxuongkiem_final: 33.4,
                    file_kiem_final_xuong: 33.5,

                    gui_report_khachhang: 34,
                    ngaykeocont_xuathang: 35,
                    phuntrung_dacbiet: 36,
                    khong_phuntrung: 37,
                    hanhuongdantem_bb: 38,
                    ngayxuongnhantem_bb: 39,
                    ngayxuongguilayout: 40,
                    ngayxacnhanlayout: 41,
                    ngaycotem_baobi: 42,
                    cont20: 43,
                    cont40: 44,
                    cont40hc: 45,
                    contle: 46,
                    hxnxh: 47,
                    hccct: 48,
                    bhchs: 49,
                    ngaytao: 50,
                    nguoitao: 51,
                    ngaycapnhat: 52,
                    nguoicapnhat: 53,
                    hoatdong: 54
                 };
                 return excelOrder[a.name] - excelOrder[b.name];
             })"
            FilterToolbar="true"
            ShowEdit ="<%$ Code: DaoRules.GetRuleEdit(Context).ToString().ToLower() %>"
            ViewFormOptions = "width:500
                        , beforeShowForm: function (formid) {
                            formid.closest('div.ui-jqdialog').dialogCenter(); 
                        }"

        EditFormOptions = "width:540

    , recreateForm: true

    , beforeShowForm: function (formid) {

        // Checkbox formatter trả về HTML; đồng bộ lại trạng thái khi mở popup.
        var selectedRowId = $('#grid_ds_kehoachxuathang').jqGrid('getGridParam', 'selrow');
        var reportCellValue = selectedRowId
            ? $('#grid_ds_kehoachxuathang').jqGrid('getCell', selectedRowId, 'gui_report_khachhang')
            : '';
        var reportChecked = /checked/i.test(reportCellValue || '')
            || /^(true|1|yes|on)$/i.test($('<div>').html(reportCellValue || '').text().trim());

        $('#gui_report_khachhang', formid)
            .prop('checked', reportChecked)
            .prop('disabled', true);

        var phunTrungCellValue = selectedRowId
            ? $('#grid_ds_kehoachxuathang').jqGrid('getCell', selectedRowId, 'phuntrung_dacbiet')
            : '';
        var phunTrungChecked = /checked/i.test(phunTrungCellValue || '')
            || /^(true|1|yes|on)$/i.test($('<div>').html(phunTrungCellValue || '').text().trim());

        $('#phuntrung_dacbiet', formid)
            .prop('checked', phunTrungChecked)
            .prop('disabled', true);

        var khongPhunTrungCellValue = selectedRowId
            ? $('#grid_ds_kehoachxuathang').jqGrid('getCell', selectedRowId, 'khong_phuntrung')
            : '';
        var khongPhunTrungChecked = /checked/i.test(khongPhunTrungCellValue || '')
            || /^(true|1|yes|on)$/i.test($('<div>').html(khongPhunTrungCellValue || '').text().trim());

        $('#khong_phuntrung', formid)
            .prop('checked', khongPhunTrungChecked)
            .prop('disabled', true);

        // Hiển thị File Attach trong popup bằng nút thao tác thật, không hiển thị HTML của link.
        if (selectedRowId) {
            var fileKhachRow = themDongFileKiemFinal(
                formid, selectedRowId, 'file_kiem_final_khach', 'File attach khách',
                'KHACH_KIEM_FINAL', '#tr_ketquakiem_final_cuoicung');
            fileKhachRow.find('td').css('border-bottom', '2px dashed #555');

            themDongFileKiemFinal(
                formid, selectedRowId, 'file_kiem_final_xuong', 'File attach xưởng',
                'XUONG_KIEM_FINAL', '#tr_ketquaxuongkiem_final');
        }

        // Phân tách các nhóm thông tin trong form bằng viền đứt phía dưới.
        $('#tr_mota, #tr_ketquakiem_inline, #tr_ketquakiem_loading, '
            + '#tr_khong_phuntrung, '
            + '#tr_ngaycotem_baobi, #tr_c_donhang_id, #tr_cbm_conlai, '
            + '#tr_ngayxonghang, #tr_ngayxacnhantem, #tr_ngayxacnhanbaobi, '
            + '#tr_ketquakiemhang', formid)
            .find('td')
            .css('border-bottom', '2px dashed #555');

        $('#ngayxacnhanbaobi', formid).change(function(){
            $('#khongkhachkiem', formid).prop('checked', true);
        });

    
        $('input[readonly], textarea[readonly]', formid)
            .css('background-color', '#f3f3f3');

        $('input:disabled, select:disabled', formid)
            .css('background-color', '#f3f3f3');

        // Thu gọn khoảng cách giữa nhãn và vùng nhập liệu trong popup.
        formid.find('td.CaptionTD')
            .css({ width: '195px', 'padding-right': '6px' });
        formid.find('td.DataTD')
            .css({ 'padding-left': '6px' });
        formid.find('td.DataTD input[type=text], td.DataTD select')
            .css('width', '260px');
        formid.find('td.DataTD textarea')
            .css('width', '260px');
        formid.find('tr.FormData td')
            .css({ 'padding-top': '5px', 'padding-bottom': '5px' });
        formid.find('td.CaptionTD').each(function () {
            $(this).contents().filter(function () {
                return this.nodeType === 3;
            }).each(function () {
                var label = $.trim(this.nodeValue).toLowerCase();
                this.nodeValue = label.length
                    ? label.charAt(0).toUpperCase() + label.slice(1)
                    : label;
            });
        }).css('text-transform', 'none');


        formid.closest('.ui-jqdialog')
            .find('.ui-jqdialog-content')
            .css({
                'max-height': '70vh',
                'overflow-y': 'auto'
            });

        formid.closest('div.ui-jqdialog').dialogCenter();
    }

    , afterSubmit: function(rs, postdata) {

        var message = $(rs.responseText).find('message').text();

        var isSuccess =
            message.indexOf('Cập nhật kế hoạch xuất hàng thành công') === 0 ||
            message.indexOf('Gửi nhân viên chứng từ thành công') === 0 ||
            message.indexOf('Đã lưu ngày xong hàng') === 0 ||
            message.indexOf('Đã lưu kế hoạch') === 0;

        if (isSuccess) {

            alert('Lưu thành công');

            $('#grid_ds_kehoachxuathang')
                .jqGrid()
                .trigger('reloadGrid');
        }

        return showMsgDialog(rs);
    }"
           




            Height = "420"
            runat="server" />


